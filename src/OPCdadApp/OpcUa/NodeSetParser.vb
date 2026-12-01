' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports System.Xml.Linq
Imports OPCdadApp.Models
Imports OPCdadApp.Utils

Namespace OPCdadApp.OpcUa

    Public Class NodeSetParser

        Private Const NsUa As String = "http://opcfoundation.org/UA/2011/03/UANodeSet.xsd"
        Private Const NsSi As String = "http://www.siemens.com/OPCUA/2017/SimaticNodeSetExtensions"

        Private ReadOnly _xNs As XNamespace = NsUa
        Private ReadOnly _xSi As XNamespace = NsSi

        Private _aliases As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Private _namespaceUris As New List(Of String)
        Private _variables As New List(Of NodeInfo)
        Private _objects As New List(Of NodeInfo)
        Private _dataTypes As New Dictionary(Of String, List(Of Tuple(Of String, String)))()
        Private _nodeMap As New Dictionary(Of String, NodeInfo)()

        Public ReadOnly Property Variables As List(Of NodeInfo)
            Get
                Return _variables
            End Get
        End Property

        Public ReadOnly Property DataTypeDefinitions As Dictionary(Of String, List(Of Tuple(Of String, String)))
            Get
                Return _dataTypes
            End Get
        End Property

        Public ReadOnly Property NamespaceUris As List(Of String)
            Get
                Return _namespaceUris
            End Get
        End Property

        Public Sub Parse(xmlPath As String)
            Logger.Info($"Parsing NodeSet XML: {xmlPath}")

            Dim doc As XDocument = XDocument.Load(xmlPath)
            Dim root = doc.Root

            ' 1. Estrai NamespaceUris
            ParseNamespaceUris(root)

            ' 2. Estrai Aliases
            ParseAliases(root)

            ' 3. Estrai UADataType (definizioni strutture)
            ParseDataTypes(root)

            ' 4. Estrai UAObject
            ParseObjects(root)

            ' 5. Estrai UAVariable
            ParseVariables(root)

            ' 6. Costruisci albero gerarchico
            BuildHierarchy()

            Logger.Info($"Parsing completato: {_variables.Count} variabili, {_objects.Count} oggetti, {_dataTypes.Count} tipi dati")
        End Sub

        Private Sub ParseNamespaceUris(root As XElement)
            Dim nsUris = root.Element(_xNs + "NamespaceUris")
            If nsUris IsNot Nothing Then
                For Each uri In nsUris.Elements(_xNs + "Uri")
                    _namespaceUris.Add(uri.Value)
                Next
            End If
        End Sub

        Private Sub ParseAliases(root As XElement)
            Dim aliases = root.Element(_xNs + "Aliases")
            If aliases IsNot Nothing Then
                For Each alias_ In aliases.Elements(_xNs + "Alias")
                    Dim name = alias_.Attribute("Alias")?.Value
                    Dim value = alias_.Value
                    If name IsNot Nothing AndAlso value IsNot Nothing Then
                        _aliases(name) = value
                    End If
                Next
            End If
            Logger.Debug($"Aliases trovati: {_aliases.Count}")
        End Sub

        Private Sub ParseDataTypes(root As XElement)
            For Each dt In root.Elements(_xNs + "UADataType")
                Dim nodeId = dt.Attribute("NodeId")?.Value
                Dim definition = dt.Element(_xNs + "Definition")
                If nodeId IsNot Nothing AndAlso definition IsNot Nothing Then
                    Dim fields As New List(Of Tuple(Of String, String))
                    For Each field In definition.Elements(_xNs + "Field")
                        Dim fieldName = field.Attribute("Name")?.Value
                        Dim fieldType = field.Attribute("DataType")?.Value
                        If fieldName IsNot Nothing AndAlso fieldType IsNot Nothing Then
                            fields.Add(Tuple.Create(fieldName, fieldType))
                        End If
                    Next
                    _dataTypes(nodeId) = fields
                End If
            Next
            Logger.Debug($"DataType con definizione: {_dataTypes.Count}")
        End Sub

        Private Sub ParseObjects(root As XElement)
            For Each obj In root.Elements(_xNs + "UAObject")
                Dim nodeId = obj.Attribute("NodeId")?.Value
                Dim browseName = obj.Attribute("BrowseName")?.Value
                Dim displayName = obj.Element(_xNs + "DisplayName")?.Value

                If nodeId IsNot Nothing Then
                    Dim info As New NodeInfo With {
                        .NodeIdString = nodeId,
                        .BrowseName = If(browseName, ""),
                        .DisplayName = If(displayName, If(browseName, ""))
                    }

                    ' Estrai riferimenti HasComponent per figli
                    ParseReferences(obj, info)

                    _objects.Add(info)
                    _nodeMap(nodeId) = info
                End If
            Next
        End Sub

        Private Sub ParseVariables(root As XElement)
            For Each var In root.Elements(_xNs + "UAVariable")
                Dim nodeId = var.Attribute("NodeId")?.Value
                Dim browseName = var.Attribute("BrowseName")?.Value
                Dim displayName = var.Element(_xNs + "DisplayName")?.Value
                Dim dataType = var.Attribute("DataType")?.Value
                Dim accessLevel = var.Attribute("AccessLevel")?.Value
                Dim valueRank = var.Attribute("ValueRank")?.Value
                Dim arrDim = var.Attribute("ArrayDimensions")?.Value

                If nodeId IsNot Nothing Then
                    ' Risolvi alias del tipo dati
                    Dim resolvedDataType = If(dataType IsNot Nothing, ResolveAlias(dataType), "")

                    Dim info As New NodeInfo With {
                        .NodeIdString = nodeId,
                        .BrowseName = If(browseName, ""),
                        .DisplayName = If(displayName, If(browseName, "")),
                        .DataType = resolvedDataType,
                        .AccessLevel = If(accessLevel IsNot Nothing, CByte(accessLevel), CByte(0)),
                        .ValueRank = If(valueRank IsNot Nothing, CInt(valueRank), -1),
                        .IsArray = (valueRank IsNot Nothing AndAlso CInt(valueRank) >= 0),
                        .ArrayDimensions = If(arrDim, "")
                    }

                    ' Estrai VariableMapping (Siemens extension)
                    Dim extensions = var.Element(_xNs + "Extensions")
                    If extensions IsNot Nothing Then
                        Dim ext = extensions.Element(_xNs + "Extension")
                        If ext IsNot Nothing Then
                            Dim mapping = ext.Element(_xSi + "VariableMapping")
                            If mapping IsNot Nothing Then
                                info.VariableMapping = mapping.Value
                            End If
                        End If
                    End If

                    ' Estrai riferimenti
                    ParseReferences(var, info)

                    _variables.Add(info)
                    _nodeMap(nodeId) = info
                End If
            Next
        End Sub

        Private Sub ParseReferences(element As XElement, info As NodeInfo)
            Dim refs = element.Element(_xNs + "References")
            If refs IsNot Nothing Then
                For Each ref_ In refs.Elements(_xNs + "Reference")
                    Dim refType = ref_.Attribute("ReferenceType")?.Value
                    Dim isForward = ref_.Attribute("IsForward")?.Value
                    Dim targetId = ref_.Value

                    ' HasComponent forward = figlio
                    If refType IsNot Nothing Then
                        Dim resolvedRefType = ResolveAlias(refType)
                        If resolvedRefType = "i=47" Then ' HasComponent
                            If isForward Is Nothing OrElse isForward <> "false" Then
                                ' E' un figlio diretto
                            End If
                        End If
                    End If
                Next
            End If
        End Sub

        Private Sub BuildHierarchy()
            ' Costruisci parent/child dai riferimenti HasComponent
            For Each var In _variables
                ' Trova il parent cercando chi ha un HasComponent verso questo nodo
            Next

            ' Associa le variabili ai loro parent object/variable
            Dim childToParent As New Dictionary(Of String, String)()

            ' Riparsa per costruire la gerarchia
            For Each kvp In _nodeMap
                Dim info = kvp.Value
                ' Cerca nei nodi originali XML (abbiamo gia' i dati nelle variabili e oggetti)
            Next
        End Sub

        Private Function ResolveAlias(aliasOrNodeId As String) As String
            Dim resolved As String = Nothing
            If _aliases.TryGetValue(aliasOrNodeId, resolved) Then
                Return resolved
            End If
            Return aliasOrNodeId
        End Function

        Public Function GetAllVariables() As List(Of NodeInfo)
            Return _variables
        End Function

        Public Function GetVariablesByMapping(mappingPrefix As String) As List(Of NodeInfo)
            Return _variables.Where(Function(v)
                                        Return v.VariableMapping IsNot Nothing AndAlso
                                               v.VariableMapping.StartsWith(mappingPrefix, StringComparison.OrdinalIgnoreCase)
                                    End Function).ToList()
        End Function

        Public Function GetUnitVariables(unitIndex As Integer) As List(Of NodeInfo)
            Dim prefix = $"""Linea"".""Stazione""[{unitIndex}]."
            Return GetVariablesByMapping(prefix)
        End Function

        Public Function FindByMapping(path As String) As NodeInfo
            Return _variables.FirstOrDefault(Function(v)
                                                 Return v.VariableMapping IsNot Nothing AndAlso
                                                        v.VariableMapping.Equals(path, StringComparison.OrdinalIgnoreCase)
                                             End Function)
        End Function

        Public Function FindByNodeId(nodeId As String) As NodeInfo
            Dim info As NodeInfo = Nothing
            _nodeMap.TryGetValue(nodeId, info)
            Return info
        End Function

        Public Function GetRootVariables() As List(Of NodeInfo)
            ' Variabili direttamente sotto "X" (senza sub-path complesso)
            Return _variables.Where(Function(v)
                                        If v.VariableMapping Is Nothing Then Return False
                                        Dim parts = v.VariableMapping.Split("."c)
                                        Return parts.Length <= 2
                                    End Function).ToList()
        End Function

    End Class

End Namespace
