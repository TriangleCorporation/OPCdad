' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports System.Xml.Linq

Namespace OPCdad.NodeSet

    ''' <summary>
    ''' Lettore e parser di file UANodeSet XML (generati da TIA Portal, UaModeler, ecc.).
    ''' Estrae variabili, tipi dati, oggetti e costruisce la gerarchia dei nodi.
    '''
    ''' IMPLEMENTAZIONE:
    ''' - Il file XML segue lo schema http://opcfoundation.org/UA/2011/03/UANodeSet.xsd
    ''' - I file Siemens TIA Portal includono estensioni nel namespace
    '''   http://www.siemens.com/OPCUA/2017/SimaticNodeSetExtensions
    ''' - Parse() carica e analizza l'intero file
    ''' - Dopo il parsing, usare Variables, DataTypes, Objects per accedere ai dati
    ''' </summary>
    Public Class NodeSetReader

        Private Const NsUa As String = "http://opcfoundation.org/UA/2011/03/UANodeSet.xsd"
        Private Const NsSi As String = "http://www.siemens.com/OPCUA/2017/SimaticNodeSetExtensions"

        Private ReadOnly _xNs As XNamespace = NsUa
        Private ReadOnly _xSi As XNamespace = NsSi

        Private ReadOnly _aliases As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _variables As New List(Of NodeSetVariable)
        Private ReadOnly _dataTypes As New List(Of NodeSetDataType)
        Private ReadOnly _objects As New List(Of NodeSetObject)
        Private ReadOnly _namespaceUris As New List(Of String)

        ''' <summary>Tutte le variabili trovate nel NodeSet</summary>
        Public ReadOnly Property Variables As List(Of NodeSetVariable)
            Get
                Return _variables
            End Get
        End Property

        ''' <summary>Tutti i tipi dati con definizione (strutture/UDT)</summary>
        Public ReadOnly Property DataTypes As List(Of NodeSetDataType)
            Get
                Return _dataTypes
            End Get
        End Property

        ''' <summary>Tutti gli oggetti</summary>
        Public ReadOnly Property Objects As List(Of NodeSetObject)
            Get
                Return _objects
            End Get
        End Property

        ''' <summary>URI dei namespace del server</summary>
        Public ReadOnly Property NamespaceUris As List(Of String)
            Get
                Return _namespaceUris
            End Get
        End Property

        ''' <summary>Alias XML definiti nel file</summary>
        Public ReadOnly Property Aliases As Dictionary(Of String, String)
            Get
                Return _aliases
            End Get
        End Property

        ''' <summary>
        ''' Parsa un file UANodeSet XML.
        ''' </summary>
        ''' <param name="xmlPath">Percorso completo del file XML</param>
        Public Sub Parse(xmlPath As String)
            _variables.Clear()
            _dataTypes.Clear()
            _objects.Clear()
            _namespaceUris.Clear()
            _aliases.Clear()

            Dim doc = XDocument.Load(xmlPath)
            Dim root = doc.Root

            ' Namespace URIs
            Dim nsUris = root.Element(_xNs + "NamespaceUris")
            If nsUris IsNot Nothing Then
                For Each uri In nsUris.Elements(_xNs + "Uri")
                    _namespaceUris.Add(uri.Value)
                Next
            End If

            ' Aliases
            Dim aliasesEl = root.Element(_xNs + "Aliases")
            If aliasesEl IsNot Nothing Then
                For Each a In aliasesEl.Elements(_xNs + "Alias")
                    Dim name = a.Attribute("Alias")?.Value
                    If name IsNot Nothing Then _aliases(name) = a.Value
                Next
            End If

            ' UADataType
            For Each dt In root.Elements(_xNs + "UADataType")
                Dim nodeId = dt.Attribute("NodeId")?.Value
                Dim browseName = dt.Attribute("BrowseName")?.Value
                Dim displayName = dt.Element(_xNs + "DisplayName")?.Value
                Dim definition = dt.Element(_xNs + "Definition")

                Dim dataType As New NodeSetDataType() With {
                    .NodeId = If(nodeId, ""),
                    .BrowseName = If(browseName, ""),
                    .DisplayName = If(displayName, "")
                }

                If definition IsNot Nothing Then
                    For Each f In definition.Elements(_xNs + "Field")
                        dataType.Fields.Add(New NodeSetField() With {
                            .Name = f.Attribute("Name")?.Value,
                            .DataType = f.Attribute("DataType")?.Value
                        })
                    Next
                End If

                _dataTypes.Add(dataType)
            Next

            ' UAObject
            For Each obj In root.Elements(_xNs + "UAObject")
                _objects.Add(New NodeSetObject() With {
                    .NodeId = obj.Attribute("NodeId")?.Value,
                    .BrowseName = obj.Attribute("BrowseName")?.Value,
                    .DisplayName = obj.Element(_xNs + "DisplayName")?.Value
                })
            Next

            ' UAVariable
            For Each v In root.Elements(_xNs + "UAVariable")
                Dim variable As New NodeSetVariable() With {
                    .NodeId = v.Attribute("NodeId")?.Value,
                    .BrowseName = v.Attribute("BrowseName")?.Value,
                    .DisplayName = v.Element(_xNs + "DisplayName")?.Value,
                    .DataType = v.Attribute("DataType")?.Value,
                    .AccessLevel = If(v.Attribute("AccessLevel")?.Value, "0"),
                    .ValueRank = If(v.Attribute("ValueRank")?.Value, "-1"),
                    .ArrayDimensions = If(v.Attribute("ArrayDimensions")?.Value, "")
                }

                ' VariableMapping Siemens
                Dim ext = v.Element(_xNs + "Extensions")?.Element(_xNs + "Extension")?.Element(_xSi + "VariableMapping")
                If ext IsNot Nothing Then
                    variable.VariableMapping = ext.Value
                End If

                ' References
                Dim refs = v.Element(_xNs + "References")
                If refs IsNot Nothing Then
                    For Each r In refs.Elements(_xNs + "Reference")
                        variable.References.Add(New NodeSetReference() With {
                            .ReferenceType = r.Attribute("ReferenceType")?.Value,
                            .IsForward = If(r.Attribute("IsForward")?.Value, "true"),
                            .Value = r.Value
                        })
                    Next
                End If

                _variables.Add(variable)
            Next
        End Sub

        ''' <summary>
        ''' Trova variabili per prefisso del VariableMapping.
        ''' </summary>
        Public Function FindByMappingPrefix(prefix As String) As List(Of NodeSetVariable)
            Return _variables.Where(Function(v) v.VariableMapping IsNot Nothing AndAlso
                                               v.VariableMapping.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList()
        End Function

        ''' <summary>
        ''' Trova un tipo dati per NodeId.
        ''' </summary>
        Public Function FindDataType(nodeId As String) As NodeSetDataType
            Return _dataTypes.FirstOrDefault(Function(d) d.NodeId = nodeId)
        End Function

        ''' <summary>
        ''' Risolve un alias nel NodeId corrispondente.
        ''' </summary>
        Public Function ResolveAlias(aliasOrNodeId As String) As String
            Dim resolved As String = Nothing
            If _aliases.TryGetValue(aliasOrNodeId, resolved) Then Return resolved
            Return aliasOrNodeId
        End Function

    End Class

    ''' <summary>Variabile dal NodeSet XML</summary>
    Public Class NodeSetVariable
        Public Property NodeId As String
        Public Property BrowseName As String
        Public Property DisplayName As String
        Public Property DataType As String
        Public Property AccessLevel As String
        Public Property ValueRank As String
        Public Property ArrayDimensions As String
        Public Property VariableMapping As String
        Public Property References As New List(Of NodeSetReference)
    End Class

    ''' <summary>Tipo dati con definizione dal NodeSet XML</summary>
    Public Class NodeSetDataType
        Public Property NodeId As String
        Public Property BrowseName As String
        Public Property DisplayName As String
        Public Property Fields As New List(Of NodeSetField)
    End Class

    ''' <summary>Campo di un tipo dati strutturato</summary>
    Public Class NodeSetField
        Public Property Name As String
        Public Property DataType As String
    End Class

    ''' <summary>Oggetto dal NodeSet XML</summary>
    Public Class NodeSetObject
        Public Property NodeId As String
        Public Property BrowseName As String
        Public Property DisplayName As String
    End Class

    ''' <summary>Riferimento OPC UA tra nodi</summary>
    Public Class NodeSetReference
        Public Property ReferenceType As String
        Public Property IsForward As String
        Public Property Value As String
    End Class

End Namespace
