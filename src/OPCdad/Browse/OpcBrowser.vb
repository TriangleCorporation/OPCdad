' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Opc.Ua
Imports Opc.Ua.Client

Namespace OPCdad.Browse

    ''' <summary>
    ''' Navigazione dell'address space OPC UA.
    ''' Permette di esplorare l'albero dei nodi del server, scoprire variabili,
    ''' oggetti e metodi disponibili.
    '''
    ''' IMPLEMENTAZIONE:
    ''' - Richiede una Session connessa (ottenuta da OpcConnectionManager)
    ''' - Browse() restituisce i figli diretti di un nodo
    ''' - BrowseTree() naviga ricorsivamente fino a una profondità specificata
    ''' - FindNode() cerca un nodo per path browse
    ''' </summary>
    Public Class OpcBrowser

        Private ReadOnly _session As Session

        ''' <summary>
        ''' Crea un browser per l'address space OPC UA.
        ''' </summary>
        ''' <param name="session">Sessione OPC UA connessa</param>
        Public Sub New(session As Session)
            _session = session
        End Sub

        ''' <summary>
        ''' Naviga i figli diretti di un nodo.
        ''' </summary>
        ''' <param name="parentNodeId">NodeId del nodo genitore (default: Objects folder)</param>
        ''' <param name="nodeClassMask">Filtro per classe nodo (default: Object + Variable)</param>
        ''' <returns>Collezione di riferimenti ai nodi figli</returns>
        Public Function Browse(Optional parentNodeId As NodeId = Nothing,
                              Optional nodeClassMask As NodeClass = NodeClass.Object Or NodeClass.Variable) As ReferenceDescriptionCollection
            If parentNodeId Is Nothing Then parentNodeId = ObjectIds.ObjectsFolder

            Dim browser As New Browser(_session) With {
                .BrowseDirection = BrowseDirection.Forward,
                .NodeClassMask = CInt(nodeClassMask),
                .ReferenceTypeId = ReferenceTypeIds.HierarchicalReferences,
                .IncludeSubtypes = True,
                .ResultMask = CUInt(BrowseResultMask.All)
            }

            Return browser.Browse(parentNodeId)
        End Function

        ''' <summary>
        ''' Naviga ricorsivamente l'address space fino alla profondità specificata.
        ''' </summary>
        ''' <param name="parentNodeId">Nodo di partenza</param>
        ''' <param name="maxDepth">Profondità massima ricorsione (default: 3)</param>
        ''' <returns>Lista piatta di tutti i nodi trovati con informazioni di livello</returns>
        Public Function BrowseTree(Optional parentNodeId As NodeId = Nothing,
                                  Optional maxDepth As Integer = 3) As List(Of BrowseNodeInfo)
            Dim results As New List(Of BrowseNodeInfo)
            BrowseRecursive(If(parentNodeId, ObjectIds.ObjectsFolder), 0, maxDepth, "", results)
            Return results
        End Function

        Private Sub BrowseRecursive(nodeId As NodeId, depth As Integer, maxDepth As Integer,
                                    parentPath As String, results As List(Of BrowseNodeInfo))
            If depth >= maxDepth Then Return

            Dim refs = Browse(nodeId)
            For Each ref_ In refs
                Dim info As New BrowseNodeInfo() With {
                    .NodeId = CType(ref_.NodeId, NodeId),
                    .BrowseName = ref_.BrowseName.Name,
                    .DisplayName = ref_.DisplayName.Text,
                    .NodeClass = ref_.NodeClass,
                    .TypeDefinition = If(ref_.TypeDefinition IsNot Nothing, ref_.TypeDefinition.ToString(), ""),
                    .Depth = depth,
                    .Path = If(String.IsNullOrEmpty(parentPath), ref_.BrowseName.Name, parentPath & "/" & ref_.BrowseName.Name)
                }
                results.Add(info)

                ' Ricorsione per oggetti e variabili con figli
                If ref_.NodeClass = NodeClass.Object OrElse ref_.NodeClass = NodeClass.Variable Then
                    BrowseRecursive(CType(ref_.NodeId, NodeId), depth + 1, maxDepth, info.Path, results)
                End If
            Next
        End Sub

        ''' <summary>
        ''' Cerca un nodo navigando tramite il percorso browse specificato.
        ''' </summary>
        ''' <param name="browsePath">Percorso browse separato da "/" (es. "Objects/Server/ServerStatus")</param>
        ''' <returns>NodeId del nodo trovato, oppure Nothing</returns>
        Public Function FindNode(browsePath As String) As NodeId
            Dim parts = browsePath.Split("/"c)
            Dim currentNodeId As NodeId = ObjectIds.ObjectsFolder

            For Each part In parts
                If String.IsNullOrEmpty(part) Then Continue For
                Dim refs = Browse(currentNodeId)
                Dim found = refs.FirstOrDefault(Function(r) r.BrowseName.Name = part OrElse r.DisplayName.Text = part)
                If found Is Nothing Then Return Nothing
                currentNodeId = CType(found.NodeId, NodeId)
            Next

            Return currentNodeId
        End Function

        ''' <summary>
        ''' Legge gli attributi di un nodo specifico.
        ''' </summary>
        Public Function ReadNodeAttributes(nodeId As NodeId) As NodeAttributeInfo
            Dim node = _session.ReadNode(nodeId)
            Dim info As New NodeAttributeInfo() With {
                .NodeId = nodeId,
                .BrowseName = node.BrowseName.Name,
                .DisplayName = node.DisplayName.Text,
                .Description = If(node.Description?.Text, ""),
                .NodeClass = node.NodeClass,
                .WriteMask = CUInt(node.WriteMask)
            }

            ' Se variabile, leggi attributi aggiuntivi
            If node.NodeClass = NodeClass.Variable Then
                Dim varNode = CType(_session.ReadNode(nodeId), VariableNode)
                info.DataType = varNode.DataType
                info.AccessLevel = varNode.AccessLevel
                info.ValueRank = varNode.ValueRank
            End If

            Return info
        End Function

    End Class

    ''' <summary>Informazioni su un nodo scoperto tramite browse</summary>
    Public Class BrowseNodeInfo
        Public Property NodeId As NodeId
        Public Property BrowseName As String
        Public Property DisplayName As String
        Public Property NodeClass As NodeClass
        Public Property TypeDefinition As String
        Public Property Depth As Integer
        Public Property Path As String
    End Class

    ''' <summary>Attributi dettagliati di un nodo</summary>
    Public Class NodeAttributeInfo
        Public Property NodeId As NodeId
        Public Property BrowseName As String
        Public Property DisplayName As String
        Public Property Description As String
        Public Property NodeClass As NodeClass
        Public Property DataType As NodeId
        Public Property AccessLevel As Byte
        Public Property ValueRank As Integer
        Public Property WriteMask As UInteger
    End Class

End Namespace
