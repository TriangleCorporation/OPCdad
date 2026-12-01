' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports System.Text
Imports Opc.Ua
Imports Opc.Ua.Client

Namespace OPCdad.Connection

    ''' <summary>
    ''' Gestisce la connessione OPC UA verso un server.
    ''' Implementa discovery degli endpoint, creazione sessione, riconnessione automatica e keepalive.
    '''
    ''' IMPLEMENTAZIONE:
    ''' - Aggiungere un riferimento NuGet a OPCFoundation.NetStandard.Opc.Ua.Client
    ''' - Creare un'istanza di OpcConnectionManager passando la configurazione applicazione
    ''' - Chiamare ConnectAsync() per connettersi a un endpoint
    ''' - La riconnessione automatica gestisce le disconnessioni temporanee
    ''' - Chiamare DisconnectAsync() per chiudere la sessione
    ''' </summary>
    Public Class OpcConnectionManager
        Implements IDisposable

        Private _session As Session
        Private _reconnectHandler As SessionReconnectHandler
        Private ReadOnly _appConfig As ApplicationConfiguration

        ''' <summary>Evento sollevato quando la sessione viene stabilita</summary>
        Public Event Connected As EventHandler
        ''' <summary>Evento sollevato quando la sessione viene chiusa</summary>
        Public Event Disconnected As EventHandler
        ''' <summary>Evento sollevato quando inizia la riconnessione automatica</summary>
        Public Event Reconnecting As EventHandler
        ''' <summary>Evento sollevato per messaggi di log</summary>
        Public Event LogMessage As EventHandler(Of String)

        ''' <summary>La sessione OPC UA corrente</summary>
        Public ReadOnly Property Session As Session
            Get
                Return _session
            End Get
        End Property

        ''' <summary>True se la sessione è connessa</summary>
        Public ReadOnly Property IsConnected As Boolean
            Get
                Return _session IsNot Nothing AndAlso _session.Connected
            End Get
        End Property

        ''' <summary>Periodo di riconnessione automatica in millisecondi (default: 10000)</summary>
        Public Property ReconnectPeriod As Integer = 10000

        ''' <summary>Intervallo KeepAlive in millisecondi (default: 5000)</summary>
        Public Property KeepAliveInterval As Integer = 5000

        ''' <summary>Timeout sessione in millisecondi (default: 60000)</summary>
        Public Property SessionTimeout As UInteger = 60000

        ''' <summary>
        ''' Crea un nuovo gestore di connessione OPC UA.
        ''' </summary>
        ''' <param name="appConfig">Configurazione applicazione OPC UA (ottenuta da OpcCertificateManager)</param>
        Public Sub New(appConfig As ApplicationConfiguration)
            _appConfig = appConfig
        End Sub

        ''' <summary>
        ''' Connette al server OPC UA specificato.
        ''' Esegue discovery dell'endpoint, seleziona la security policy e crea la sessione.
        ''' </summary>
        ''' <param name="endpointUrl">URL del server OPC UA (es. opc.tcp://192.168.0.1:4840)</param>
        ''' <param name="securityMode">Modalità di sicurezza (None, Sign, SignAndEncrypt)</param>
        ''' <param name="identity">Identità utente (default: anonimo)</param>
        Public Async Function ConnectAsync(endpointUrl As String,
                                           Optional securityMode As MessageSecurityMode = MessageSecurityMode.None,
                                           Optional identity As IUserIdentity = Nothing) As Task

            If IsConnected Then
                Await DisconnectAsync()
            End If

            RaiseEvent LogMessage(Me, $"Connessione a {endpointUrl}...")

            ' Discovery endpoint
            Dim selectedEndpoint = CoreClientUtils.SelectEndpoint(_appConfig, endpointUrl, securityMode <> MessageSecurityMode.None)
            selectedEndpoint.SecurityMode = securityMode

            Dim endpointConfig = New ConfiguredEndpoint(Nothing, selectedEndpoint, EndpointConfiguration.Create(_appConfig))

            ' Identità: default anonima
            If identity Is Nothing Then
                identity = New UserIdentity()
            End If

            ' Crea sessione
            _session = Await Session.Create(
                _appConfig,
                endpointConfig,
                True,
                _appConfig.ApplicationName,
                SessionTimeout,
                identity,
                Nothing
            )

            _session.KeepAliveInterval = KeepAliveInterval
            AddHandler _session.KeepAlive, AddressOf OnKeepAlive

            RaiseEvent LogMessage(Me, $"Connesso: SessionId={_session.SessionId}")
            RaiseEvent Connected(Me, EventArgs.Empty)
        End Function

        ''' <summary>
        ''' Connette con autenticazione username/password.
        ''' </summary>
        Public Async Function ConnectWithCredentialsAsync(endpointUrl As String,
                                                          username As String,
                                                          password As String,
                                                          Optional securityMode As MessageSecurityMode = MessageSecurityMode.SignAndEncrypt) As Task
            Dim identity As New UserIdentity(username, Encoding.UTF8.GetBytes(password))
            Await ConnectAsync(endpointUrl, securityMode, identity)
        End Function

        ''' <summary>
        ''' Disconnette dal server OPC UA.
        ''' Chiude subscription, sessione e libera risorse.
        ''' </summary>
        Public Async Function DisconnectAsync() As Task
            _reconnectHandler?.Dispose()
            _reconnectHandler = Nothing

            If _session IsNot Nothing Then
                Try
                    Await _session.CloseAsync()
                Catch
                End Try
                _session.Dispose()
                _session = Nothing
            End If

            RaiseEvent LogMessage(Me, "Disconnesso")
            RaiseEvent Disconnected(Me, EventArgs.Empty)
        End Function

        ''' <summary>
        ''' Restituisce l'elenco degli endpoint disponibili sul server.
        ''' Utile per mostrare le opzioni di security policy all'utente.
        ''' </summary>
        Public Async Function DiscoverEndpointsAsync(discoveryUrl As String) As Task(Of EndpointDescriptionCollection)
            RaiseEvent LogMessage(Me, $"Discovery endpoint: {discoveryUrl}")
            Dim selectedEndpoint = CoreClientUtils.SelectEndpoint(_appConfig, discoveryUrl, True)
            ' Per lista completa, usare DiscoveryClient
            Dim dc = Await DiscoveryClient.CreateAsync(_appConfig, New Uri(discoveryUrl))
            Dim result = Await dc.GetEndpointsAsync(Nothing)
            Await dc.CloseAsync()
            Return result
        End Function

        Private Sub OnKeepAlive(session As Session, e As KeepAliveEventArgs)
            If e IsNot Nothing AndAlso ServiceResult.IsBad(e.Status) Then
                RaiseEvent LogMessage(Me, $"KeepAlive fallito: {e.Status}")

                If _reconnectHandler Is Nothing Then
                    RaiseEvent Reconnecting(Me, EventArgs.Empty)
                    _reconnectHandler = New SessionReconnectHandler(CType(Nothing, ITelemetryContext), False, -1)
                    _reconnectHandler.BeginReconnect(session, ReconnectPeriod, AddressOf OnReconnectComplete)
                End If
            End If
        End Sub

        Private Sub OnReconnectComplete(sender As Object, e As EventArgs)
            If _reconnectHandler Is Nothing Then Return

            Dim newSession = _reconnectHandler.Session
            If newSession IsNot Nothing Then
                _session = CType(newSession, Session)
                RaiseEvent LogMessage(Me, "Riconnesso con successo")
                RaiseEvent Connected(Me, EventArgs.Empty)
            End If

            _reconnectHandler.Dispose()
            _reconnectHandler = Nothing
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            _reconnectHandler?.Dispose()
            _session?.Dispose()
        End Sub

    End Class

End Namespace
