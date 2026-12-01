' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Opc.Ua
Imports Opc.Ua.Client

Namespace OPCdad.ReadWrite

    ''' <summary>
    ''' Lettura e scrittura variabili OPC UA con supporto batch e chunking automatico.
    '''
    ''' IMPLEMENTAZIONE:
    ''' - La lettura singola usa Session.ReadValue()
    ''' - La lettura batch usa Session.Read() con chunking automatico (max 500 nodi per chiamata)
    ''' - La scrittura singola usa Session.Write() con conversione tipo automatica
    ''' - La scrittura batch consente di scrivere più variabili in una sola operazione
    '''
    ''' NOTE SIEMENS S7-1500:
    ''' - MaxNodesPerRead tipicamente 500 (configurabile nel progetto TIA Portal)
    ''' - AccessLevel=1 nel NodeSet XML indica ReadOnly, ma il software tenta la scrittura
    '''   lasciando al server la decisione finale
    ''' - I tipi dati Siemens (BYTE, WORD, DWORD, TIME) sono mappati ai tipi OPC UA standard
    ''' </summary>
    Public Class OpcReadWriter

        Private ReadOnly _session As Session

        ''' <summary>Massimo numero di nodi per singola chiamata Read (default: 500)</summary>
        Public Property MaxNodesPerRead As Integer = 500

        ''' <summary>Massimo numero di nodi per singola chiamata Write (default: 500)</summary>
        Public Property MaxNodesPerWrite As Integer = 500

        ''' <summary>
        ''' Crea un lettore/scrittore OPC UA.
        ''' </summary>
        ''' <param name="session">Sessione OPC UA connessa</param>
        Public Sub New(session As Session)
            _session = session
        End Sub

        ' ========== LETTURA ==========

        ''' <summary>
        ''' Legge il valore di una singola variabile.
        ''' </summary>
        ''' <param name="nodeId">NodeId della variabile da leggere</param>
        ''' <returns>DataValue con valore, timestamp e status code</returns>
        Public Function ReadValue(nodeId As NodeId) As DataValue
            Return _session.ReadValue(nodeId)
        End Function

        ''' <summary>
        ''' Legge il valore di una variabile e lo restituisce come tipo specifico.
        ''' </summary>
        ''' <typeparam name="T">Tipo atteso del valore</typeparam>
        Public Function ReadValue(Of T)(nodeId As NodeId) As T
            Dim dv = _session.ReadValue(nodeId)
            If dv.Value Is Nothing Then Return Nothing
            Return CType(Convert.ChangeType(dv.Value, GetType(T)), T)
        End Function

        ''' <summary>
        ''' Legge il valore di una variabile specificata come stringa NodeId.
        ''' </summary>
        Public Function ReadValue(nodeIdString As String) As DataValue
            Return ReadValue(NodeId.Parse(nodeIdString))
        End Function

        ''' <summary>
        ''' Legge più variabili in batch con chunking automatico.
        ''' Le richieste vengono suddivise in blocchi di MaxNodesPerRead per rispettare
        ''' i limiti del server (tipicamente 500 per Siemens S7-1500).
        ''' </summary>
        ''' <param name="nodeIds">Lista di NodeId da leggere</param>
        ''' <returns>Lista di DataValue nello stesso ordine dei nodeIds</returns>
        Public Function ReadValues(nodeIds As IList(Of NodeId)) As List(Of DataValue)
            Dim allResults As New List(Of DataValue)

            For i As Integer = 0 To nodeIds.Count - 1 Step MaxNodesPerRead
                Dim chunk = nodeIds.Skip(i).Take(MaxNodesPerRead).ToList()
                Dim readCollection As New ReadValueIdCollection()
                For Each nid In chunk
                    readCollection.Add(New ReadValueId() With {
                        .NodeId = nid,
                        .AttributeId = Attributes.Value
                    })
                Next

                Dim results As DataValueCollection = Nothing
                Dim diagnostics As DiagnosticInfoCollection = Nothing
                _session.Read(Nothing, 0, TimestampsToReturn.Both, readCollection, results, diagnostics)
                allResults.AddRange(results)
            Next

            Return allResults
        End Function

        ''' <summary>
        ''' Legge variabili specificando i NodeId come stringhe.
        ''' </summary>
        Public Function ReadValues(nodeIdStrings As IEnumerable(Of String)) As List(Of DataValue)
            Return ReadValues(nodeIdStrings.Select(Function(s) NodeId.Parse(s)).ToList())
        End Function

        ' ========== SCRITTURA ==========

        ''' <summary>
        ''' Scrive un valore su una variabile OPC UA.
        ''' </summary>
        ''' <param name="nodeId">NodeId della variabile</param>
        ''' <param name="value">Valore da scrivere (deve essere del tipo corretto)</param>
        ''' <returns>StatusCode dell'operazione</returns>
        Public Function WriteValue(nodeId As NodeId, value As Object) As StatusCode
            Dim wv As New WriteValue() With {
                .NodeId = nodeId,
                .AttributeId = Attributes.Value,
                .Value = New DataValue(New Opc.Ua.Variant(value))
            }

            Dim wvc As New WriteValueCollection()
            wvc.Add(wv)

            Dim results As StatusCodeCollection = Nothing
            Dim diagnostics As DiagnosticInfoCollection = Nothing
            _session.Write(Nothing, wvc, results, diagnostics)

            Return results(0)
        End Function

        ''' <summary>
        ''' Scrive un valore specificando il NodeId come stringa.
        ''' </summary>
        Public Function WriteValue(nodeIdString As String, value As Object) As StatusCode
            Return WriteValue(NodeId.Parse(nodeIdString), value)
        End Function

        ''' <summary>
        ''' Scrive un valore con conversione tipo automatica.
        ''' </summary>
        ''' <param name="nodeId">NodeId della variabile</param>
        ''' <param name="valueString">Valore come stringa</param>
        ''' <param name="targetType">Tipo CLR di destinazione</param>
        Public Function WriteValueWithConversion(nodeId As NodeId, valueString As String, targetType As Type) As StatusCode
            Dim converted = Convert.ChangeType(valueString, targetType, Globalization.CultureInfo.InvariantCulture)
            Return WriteValue(nodeId, converted)
        End Function

        ''' <summary>
        ''' Scrive più variabili in batch.
        ''' </summary>
        ''' <param name="writeRequests">Lista di (NodeId, valore) da scrivere</param>
        ''' <returns>Lista di StatusCode per ogni scrittura</returns>
        Public Function WriteValues(writeRequests As IList(Of WriteRequest)) As List(Of StatusCode)
            Dim allResults As New List(Of StatusCode)

            For i As Integer = 0 To writeRequests.Count - 1 Step MaxNodesPerWrite
                Dim chunk = writeRequests.Skip(i).Take(MaxNodesPerWrite).ToList()
                Dim wvc As New WriteValueCollection()
                For Each req In chunk
                    wvc.Add(New WriteValue() With {
                        .NodeId = req.NodeId,
                        .AttributeId = Attributes.Value,
                        .Value = New DataValue(New Opc.Ua.Variant(req.Value))
                    })
                Next

                Dim results As StatusCodeCollection = Nothing
                Dim diagnostics As DiagnosticInfoCollection = Nothing
                _session.Write(Nothing, wvc, results, diagnostics)
                allResults.AddRange(results.Select(Function(s) s))
            Next

            Return allResults
        End Function

    End Class

    ''' <summary>Richiesta di scrittura OPC UA</summary>
    Public Class WriteRequest
        ''' <summary>NodeId della variabile da scrivere</summary>
        Public Property NodeId As NodeId
        ''' <summary>Valore da scrivere</summary>
        Public Property Value As Object

        Public Sub New()
        End Sub

        Public Sub New(nodeId As NodeId, value As Object)
            Me.NodeId = nodeId
            Me.Value = value
        End Sub
    End Class

End Namespace
