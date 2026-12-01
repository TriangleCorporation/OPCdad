' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Opc.Ua
Imports Opc.Ua.Client

Namespace OPCdad.Subscription

    ''' <summary>
    ''' Gestisce le subscription OPC UA per il monitoraggio real-time delle variabili.
    '''
    ''' IMPLEMENTAZIONE:
    ''' - Creare un'istanza passando la Session connessa
    ''' - Chiamare CreateSubscription() per creare una subscription
    ''' - Usare AddMonitoredItem() per aggiungere variabili da monitorare
    ''' - Sottoscrivere l'evento DataChanged per ricevere notifiche
    ''' - La subscription gestisce automaticamente il buffering e la coda
    '''
    ''' NOTE:
    ''' - Il PublishingInterval definisce la frequenza di invio notifiche dal server
    ''' - Il SamplingInterval definisce la frequenza di campionamento per ogni item
    ''' - Il QueueSize definisce quanti valori vengono bufferizzati per ogni item
    ''' </summary>
    Public Class OpcSubscriptionManager
        Implements IDisposable

        Private _session As Session
        Private _subscription As Opc.Ua.Client.Subscription
        Private ReadOnly _monitoredItems As New Dictionary(Of String, MonitoredItem)

        ''' <summary>Evento sollevato quando un valore monitorato cambia</summary>
        Public Event DataChanged As EventHandler(Of OpcDataChangedEventArgs)

        ''' <summary>Evento per messaggi di log</summary>
        Public Event LogMessage As EventHandler(Of String)

        ''' <summary>True se la subscription è attiva</summary>
        Public ReadOnly Property IsActive As Boolean
            Get
                Return _subscription IsNot Nothing AndAlso _subscription.Created
            End Get
        End Property

        ''' <summary>Numero di items monitorati</summary>
        Public ReadOnly Property MonitoredItemCount As Integer
            Get
                Return _monitoredItems.Count
            End Get
        End Property

        ''' <summary>
        ''' Crea un gestore di subscription.
        ''' </summary>
        ''' <param name="session">Sessione OPC UA connessa</param>
        Public Sub New(session As Session)
            _session = session
        End Sub

        ''' <summary>
        ''' Crea una nuova subscription con l'intervallo di pubblicazione specificato.
        ''' </summary>
        ''' <param name="publishingIntervalMs">Intervallo di pubblicazione in ms (default: 1000)</param>
        ''' <returns>La subscription creata</returns>
        Public Function CreateSubscription(Optional publishingIntervalMs As Integer = 1000) As Opc.Ua.Client.Subscription
            If _subscription IsNot Nothing Then
                RemoveSubscription()
            End If

            _subscription = New Opc.Ua.Client.Subscription(_session.DefaultSubscription) With {
                .Handle = Me,
                .PublishingInterval = publishingIntervalMs,
                .PublishingEnabled = True,
                .LifetimeCount = 1000,
                .KeepAliveCount = 10,
                .MaxNotificationsPerPublish = 1000
            }

            _session.AddSubscription(_subscription)
            _subscription.Create()

            RaiseEvent LogMessage(Me, $"Subscription creata: intervallo={publishingIntervalMs}ms")
            Return _subscription
        End Function

        ''' <summary>
        ''' Aggiunge una variabile al monitoraggio.
        ''' </summary>
        ''' <param name="nodeId">NodeId della variabile da monitorare</param>
        ''' <param name="displayName">Nome visualizzato per la variabile</param>
        ''' <param name="samplingIntervalMs">Intervallo di campionamento in ms (default: 500)</param>
        ''' <param name="queueSize">Dimensione coda notifiche (default: 10)</param>
        ''' <returns>MonitoredItem creato</returns>
        Public Function AddMonitoredItem(nodeId As NodeId,
                                        Optional displayName As String = Nothing,
                                        Optional samplingIntervalMs As Integer = 500,
                                        Optional queueSize As UInteger = 10) As MonitoredItem
            If _subscription Is Nothing Then
                CreateSubscription()
            End If

            Dim key = nodeId.ToString()
            If _monitoredItems.ContainsKey(key) Then Return _monitoredItems(key)

            Dim item As New MonitoredItem(_subscription.DefaultItem) With {
                .StartNodeId = nodeId,
                .DisplayName = If(displayName, nodeId.ToString()),
                .SamplingInterval = samplingIntervalMs,
                .QueueSize = queueSize,
                .DiscardOldest = True
            }

            AddHandler item.Notification, AddressOf OnNotification
            _subscription.AddItem(item)
            _subscription.ApplyChanges()

            _monitoredItems(key) = item
            Return item
        End Function

        ''' <summary>
        ''' Aggiunge una variabile specificando il NodeId come stringa.
        ''' </summary>
        Public Function AddMonitoredItem(nodeIdString As String,
                                        Optional displayName As String = Nothing,
                                        Optional samplingIntervalMs As Integer = 500) As MonitoredItem
            Return AddMonitoredItem(NodeId.Parse(nodeIdString), displayName, samplingIntervalMs)
        End Function

        ''' <summary>
        ''' Aggiunge più variabili al monitoraggio in una sola operazione.
        ''' </summary>
        Public Sub AddMonitoredItems(nodeIds As IEnumerable(Of NodeId),
                                    Optional samplingIntervalMs As Integer = 500)
            If _subscription Is Nothing Then CreateSubscription()

            For Each nid In nodeIds
                Dim key = nid.ToString()
                If _monitoredItems.ContainsKey(key) Then Continue For

                Dim item As New MonitoredItem(_subscription.DefaultItem) With {
                    .StartNodeId = nid,
                    .DisplayName = nid.ToString(),
                    .SamplingInterval = samplingIntervalMs,
                    .QueueSize = 10,
                    .DiscardOldest = True
                }
                AddHandler item.Notification, AddressOf OnNotification
                _subscription.AddItem(item)
                _monitoredItems(key) = item
            Next

            _subscription.ApplyChanges()
        End Sub

        ''' <summary>
        ''' Rimuove una variabile dal monitoraggio.
        ''' </summary>
        Public Sub RemoveMonitoredItem(nodeId As NodeId)
            Dim key = nodeId.ToString()
            Dim item As MonitoredItem = Nothing
            If _monitoredItems.TryGetValue(key, item) Then
                _subscription.RemoveItem(item)
                _subscription.ApplyChanges()
                _monitoredItems.Remove(key)
            End If
        End Sub

        ''' <summary>
        ''' Rimuove tutte le variabili monitorate.
        ''' </summary>
        Public Sub RemoveAllMonitoredItems()
            For Each item In _monitoredItems.Values
                _subscription.RemoveItem(item)
            Next
            _subscription.ApplyChanges()
            _monitoredItems.Clear()
        End Sub

        ''' <summary>
        ''' Rimuove la subscription e tutti i monitored items.
        ''' </summary>
        Public Sub RemoveSubscription()
            If _subscription IsNot Nothing Then
                _monitoredItems.Clear()
                Try
                    _session.RemoveSubscription(_subscription)
                Catch
                End Try
                _subscription = Nothing
            End If
        End Sub

        ''' <summary>
        ''' Modifica l'intervallo di pubblicazione.
        ''' </summary>
        Public Sub SetPublishingInterval(intervalMs As Integer)
            If _subscription IsNot Nothing Then
                _subscription.PublishingInterval = intervalMs
                _subscription.Modify()
            End If
        End Sub

        ''' <summary>
        ''' Attiva/disattiva la pubblicazione.
        ''' </summary>
        Public Sub SetPublishingEnabled(enabled As Boolean)
            If _subscription IsNot Nothing Then
                _subscription.SetPublishingMode(enabled)
            End If
        End Sub

        ''' <summary>
        ''' Ricollega il gestore dopo una riconnessione. Quando l'SDK ricrea la sessione clona
        ''' subscription, monitored items e relativi eventi: qui si ripuntano i riferimenti ai cloni.
        ''' </summary>
        Friend Sub Reattach(session As Session)
            _session = session
            If _subscription Is Nothing Then Return

            _subscription = session.Subscriptions.FirstOrDefault(Function(s) s.Handle Is Me)

            Dim keys = _monitoredItems.Keys.ToHashSet()
            _monitoredItems.Clear()
            If _subscription Is Nothing Then
                RaiseEvent LogMessage(Me, "Subscription non recuperata dopo la riconnessione")
                Return
            End If

            For Each item In _subscription.MonitoredItems
                Dim key = item.StartNodeId.ToString()
                If keys.Contains(key) Then _monitoredItems(key) = item
            Next
        End Sub

        Private Sub OnNotification(item As MonitoredItem, e As MonitoredItemNotificationEventArgs)
            Dim notification = TryCast(e.NotificationValue, MonitoredItemNotification)
            If notification Is Nothing Then Return

            RaiseEvent DataChanged(Me, New OpcDataChangedEventArgs() With {
                .NodeId = item.StartNodeId.ToString(),
                .DisplayName = item.DisplayName,
                .Value = notification.Value?.Value,
                .StatusCode = notification.Value.StatusCode,
                .SourceTimestamp = notification.Value.SourceTimestamp,
                .ServerTimestamp = notification.Value.ServerTimestamp
            })
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            RemoveSubscription()
        End Sub

    End Class

    ''' <summary>Argomenti evento per cambio valore OPC UA</summary>
    Public Class OpcDataChangedEventArgs
        Inherits EventArgs
        ''' <summary>NodeId della variabile (stringa)</summary>
        Public Property NodeId As String
        ''' <summary>Nome visualizzato</summary>
        Public Property DisplayName As String
        ''' <summary>Nuovo valore</summary>
        Public Property Value As Object
        ''' <summary>Status code OPC UA</summary>
        Public Property StatusCode As StatusCode
        ''' <summary>Timestamp della sorgente</summary>
        Public Property SourceTimestamp As DateTime
        ''' <summary>Timestamp del server</summary>
        Public Property ServerTimestamp As DateTime
    End Class

End Namespace
