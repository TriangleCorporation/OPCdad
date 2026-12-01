' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Opc.Ua
Imports OPCdad.Browse
Imports OPCdad.Certificates
Imports OPCdad.Connection
Imports OPCdad.Diagnostics
Imports OPCdad.ReadWrite
Imports OPCdad.Subscription

Namespace OPCdad

    ''' <summary>
    ''' Classe facade che unifica tutte le funzionalità del toolkit OPCdad.
    ''' Fornisce un'interfaccia semplificata per:
    ''' - Gestione certificati
    ''' - Connessione/disconnessione
    ''' - Navigazione address space (Browse)
    ''' - Lettura e scrittura variabili
    ''' - Subscription per monitoraggio real-time
    ''' - Diagnostica server
    '''
    ''' ESEMPIO DI UTILIZZO:
    ''' <code>
    ''' Dim toolkit As New OPCdadToolkit()
    ''' toolkit.ApplicationName = "MiaApp"
    ''' Await toolkit.InitializeAsync()
    ''' Await toolkit.ConnectAsync("opc.tcp://192.168.0.1:4840")
    '''
    ''' ' Lettura
    ''' Dim valore = toolkit.Reader.ReadValue(Of Boolean)(NodeId.Parse("ns=2;i=7"))
    '''
    ''' ' Scrittura
    ''' toolkit.Reader.WriteValue(NodeId.Parse("ns=2;i=8"), True)
    '''
    ''' ' Subscription
    ''' toolkit.SubscriptionManager.AddMonitoredItem(NodeId.Parse("ns=2;i=7"), "PLC_RUN")
    ''' AddHandler toolkit.SubscriptionManager.DataChanged, Sub(s, e)
    '''     Console.WriteLine($"{e.DisplayName} = {e.Value}")
    ''' End Sub
    '''
    ''' ' Browse
    ''' Dim nodi = toolkit.Browser.Browse()
    '''
    ''' ' Diagnostica
    ''' Dim status = toolkit.Diagnostics.GetServerStatus()
    '''
    ''' Await toolkit.DisconnectAsync()
    ''' </code>
    ''' </summary>
    Public Class OPCdadToolkit
        Implements IDisposable

        Private _certManager As OpcCertificateManager
        Private _connManager As OpcConnectionManager
        Private _browser As OpcBrowser
        Private _readWriter As OpcReadWriter
        Private _subManager As OpcSubscriptionManager
        Private _diagnostics As OpcDiagnostics

        ''' <summary>Evento connessione stabilita</summary>
        Public Event Connected As EventHandler
        ''' <summary>Evento disconnessione</summary>
        Public Event Disconnected As EventHandler
        ''' <summary>Evento riconnessione in corso</summary>
        Public Event Reconnecting As EventHandler
        ''' <summary>Evento messaggi di log</summary>
        Public Event LogMessage As EventHandler(Of String)

        ''' <summary>Nome applicazione (impostare prima di InitializeAsync)</summary>
        Public Property ApplicationName As String = "OPCdad"

        ''' <summary>URI applicazione (impostare prima di InitializeAsync)</summary>
        Public Property ApplicationUri As String = "urn:OPCdad"

        ''' <summary>Percorso store certificati (impostare prima di InitializeAsync, o lasciare vuoto per default)</summary>
        Public Property CertificateStorePath As String

        ''' <summary>Auto-accetta certificati non trusted (default: True per test)</summary>
        Public Property AutoAcceptCertificates As Boolean = True

        ''' <summary>True se connesso al server</summary>
        Public ReadOnly Property IsConnected As Boolean
            Get
                Return _connManager IsNot Nothing AndAlso _connManager.IsConnected
            End Get
        End Property

        ''' <summary>Gestore certificati</summary>
        Public ReadOnly Property CertificateManager As OpcCertificateManager
            Get
                Return _certManager
            End Get
        End Property

        ''' <summary>Browser dell'address space (disponibile dopo la connessione)</summary>
        Public ReadOnly Property Browser As OpcBrowser
            Get
                Return _browser
            End Get
        End Property

        ''' <summary>Lettore/scrittore variabili (disponibile dopo la connessione)</summary>
        Public ReadOnly Property Reader As OpcReadWriter
            Get
                Return _readWriter
            End Get
        End Property

        ''' <summary>Gestore subscription (disponibile dopo la connessione)</summary>
        Public ReadOnly Property SubscriptionManager As OpcSubscriptionManager
            Get
                Return _subManager
            End Get
        End Property

        ''' <summary>Diagnostica server (disponibile dopo la connessione)</summary>
        Public ReadOnly Property Diagnostics As OpcDiagnostics
            Get
                Return _diagnostics
            End Get
        End Property

        ''' <summary>
        ''' Inizializza il toolkit: crea configurazione OPC UA e certificate store.
        ''' Chiamare una sola volta all'avvio dell'applicazione.
        ''' </summary>
        Public Async Function InitializeAsync() As Task
            _certManager = New OpcCertificateManager() With {
                .ApplicationName = ApplicationName,
                .ApplicationUri = ApplicationUri,
                .CertificateStorePath = CertificateStorePath,
                .AutoAcceptUntrustedCertificates = AutoAcceptCertificates
            }

            AddHandler _certManager.LogMessage, Sub(s, msg) RaiseEvent LogMessage(Me, msg)

            Dim appConfig = Await _certManager.InitializeAsync()

            _connManager = New OpcConnectionManager(appConfig)
            AddHandler _connManager.Connected, Sub(s, e)
                                                   InitializeSessionTools()
                                                   RaiseEvent Connected(Me, EventArgs.Empty)
                                               End Sub
            AddHandler _connManager.Disconnected, Sub(s, e) RaiseEvent Disconnected(Me, EventArgs.Empty)
            AddHandler _connManager.Reconnecting, Sub(s, e) RaiseEvent Reconnecting(Me, EventArgs.Empty)
            AddHandler _connManager.LogMessage, Sub(s, msg) RaiseEvent LogMessage(Me, msg)

            RaiseEvent LogMessage(Me, "OPCdad inizializzato")
        End Function

        ''' <summary>
        ''' Connette al server OPC UA.
        ''' </summary>
        Public Async Function ConnectAsync(endpointUrl As String,
                                           Optional securityMode As MessageSecurityMode = MessageSecurityMode.None) As Task
            If IsConnected Then Await DisconnectAsync()
            Await _connManager.ConnectAsync(endpointUrl, securityMode)
        End Function

        ''' <summary>
        ''' Connette con autenticazione username/password.
        ''' </summary>
        Public Async Function ConnectWithCredentialsAsync(endpointUrl As String,
                                                          username As String,
                                                          password As String) As Task
            If IsConnected Then Await DisconnectAsync()
            Await _connManager.ConnectWithCredentialsAsync(endpointUrl, username, password)
        End Function

        ''' <summary>
        ''' Disconnette dal server.
        ''' </summary>
        Public Async Function DisconnectAsync() As Task
            _subManager?.Dispose()
            _subManager = Nothing
            _browser = Nothing
            _readWriter = Nothing
            _diagnostics = Nothing
            Await _connManager.DisconnectAsync()
        End Function

        ''' <summary>
        ''' Discovery degli endpoint disponibili sul server.
        ''' </summary>
        Public Async Function DiscoverEndpointsAsync(discoveryUrl As String) As Task(Of EndpointDescriptionCollection)
            Return Await _connManager.DiscoverEndpointsAsync(discoveryUrl)
        End Function

        Private Sub InitializeSessionTools()
            Dim session = _connManager.Session
            _browser = New OpcBrowser(session)
            _readWriter = New OpcReadWriter(session)
            ' Dopo una riconnessione il gestore resta lo stesso, con i suoi eventi e le sue variabili
            If _subManager Is Nothing Then
                _subManager = New OpcSubscriptionManager(session)
            Else
                _subManager.Reattach(session)
            End If
            _diagnostics = New OpcDiagnostics(session)
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            _subManager?.Dispose()
            _connManager?.Dispose()
        End Sub

    End Class

End Namespace
