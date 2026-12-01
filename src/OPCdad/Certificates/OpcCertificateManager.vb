' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports System.IO
Imports System.Security.Cryptography
Imports System.Security.Cryptography.X509Certificates
Imports Opc.Ua
Imports Opc.Ua.Security.Certificates

Namespace OPCdad.Certificates

    ''' <summary>
    ''' Gestisce i certificati X.509 per OPC UA.
    ''' Utilizza DirectoryCertificateStore per massima portabilità (non richiede privilegi amministratore).
    '''
    ''' IMPLEMENTAZIONE:
    ''' - Chiamare InitializeAsync() una sola volta all'avvio dell'applicazione
    ''' - Il metodo crea automaticamente le directory dello store e genera un certificato se mancante
    ''' - Usare AppConfiguration per passarlo a OpcConnectionManager
    ''' - Per ambienti di test: impostare AutoAcceptUntrustedCertificates = True
    ''' - Per produzione: usare TrustCertificateAsync() per accettare certificati server specifici
    '''
    ''' STRUTTURA STORE:
    '''   certificates/own/certs/       -> certificato applicazione (.der)
    '''   certificates/own/private/     -> chiave privata (.pfx)
    '''   certificates/trusted/certs/   -> certificati server trusted
    '''   certificates/issuer/certs/    -> certificati CA
    '''   certificates/rejected/certs/  -> certificati rifiutati
    ''' </summary>
    Public Class OpcCertificateManager

        Private _appConfig As ApplicationConfiguration

        ''' <summary>Evento per validazione personalizzata dei certificati</summary>
        Public Event CertificateValidationRequired(certificate As X509Certificate2, ByRef accept As Boolean)

        ''' <summary>Evento per messaggi di log</summary>
        Public Event LogMessage As EventHandler(Of String)

        ''' <summary>La configurazione applicazione OPC UA completa</summary>
        Public ReadOnly Property AppConfiguration As ApplicationConfiguration
            Get
                Return _appConfig
            End Get
        End Property

        ''' <summary>Nome applicazione (usato nel certificato)</summary>
        Public Property ApplicationName As String = "OPCdad"

        ''' <summary>URI applicazione (usato nel certificato)</summary>
        Public Property ApplicationUri As String = "urn:OPCdad"

        ''' <summary>Percorso base dello store certificati (default: certificates/ nella directory dell'app)</summary>
        Public Property CertificateStorePath As String

        ''' <summary>Se True, accetta automaticamente tutti i certificati server non trusted (solo per test!)</summary>
        Public Property AutoAcceptUntrustedCertificates As Boolean = True

        ''' <summary>Timeout operazioni in millisecondi</summary>
        Public Property OperationTimeout As Integer = 60000

        ''' <summary>
        ''' Inizializza la configurazione OPC UA e il certificate store.
        ''' Genera un certificato self-signed se non presente.
        ''' </summary>
        ''' <returns>ApplicationConfiguration pronta per l'uso</returns>
        Public Async Function InitializeAsync() As Task(Of ApplicationConfiguration)

            If String.IsNullOrEmpty(CertificateStorePath) Then
                CertificateStorePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "certificates")
            End If

            ' Crea le directory dello store
            EnsureDirectory(Path.Combine(CertificateStorePath, "own", "certs"))
            EnsureDirectory(Path.Combine(CertificateStorePath, "own", "private"))
            EnsureDirectory(Path.Combine(CertificateStorePath, "trusted", "certs"))
            EnsureDirectory(Path.Combine(CertificateStorePath, "issuer", "certs"))
            EnsureDirectory(Path.Combine(CertificateStorePath, "rejected", "certs"))

            _appConfig = New ApplicationConfiguration() With {
                .ApplicationName = ApplicationName,
                .ApplicationUri = ApplicationUri,
                .ApplicationType = ApplicationType.Client,
                .SecurityConfiguration = New SecurityConfiguration() With {
                    .ApplicationCertificate = New CertificateIdentifier() With {
                        .StoreType = CertificateStoreType.Directory,
                        .StorePath = Path.Combine(CertificateStorePath, "own"),
                        .SubjectName = $"CN={ApplicationName}, O=OPCdad, DC=localhost"
                    },
                    .TrustedIssuerCertificates = New CertificateTrustList() With {
                        .StoreType = CertificateStoreType.Directory,
                        .StorePath = Path.Combine(CertificateStorePath, "issuer")
                    },
                    .TrustedPeerCertificates = New CertificateTrustList() With {
                        .StoreType = CertificateStoreType.Directory,
                        .StorePath = Path.Combine(CertificateStorePath, "trusted")
                    },
                    .RejectedCertificateStore = New CertificateTrustList() With {
                        .StoreType = CertificateStoreType.Directory,
                        .StorePath = Path.Combine(CertificateStorePath, "rejected")
                    },
                    .AutoAcceptUntrustedCertificates = AutoAcceptUntrustedCertificates
                },
                .TransportConfigurations = New TransportConfigurationCollection(),
                .TransportQuotas = New TransportQuotas() With {
                    .OperationTimeout = OperationTimeout,
                    .MaxStringLength = 1048576,
                    .MaxByteStringLength = 4194304,
                    .MaxArrayLength = 65535,
                    .MaxMessageSize = 4194304,
                    .MaxBufferSize = 65535
                },
                .ClientConfiguration = New ClientConfiguration() With {
                    .DefaultSessionTimeout = OperationTimeout
                }
            }

            Await _appConfig.ValidateAsync(ApplicationType.Client)

            ' Verifica/genera certificato
            Dim cert = Await _appConfig.SecurityConfiguration.ApplicationCertificate.FindAsync(True)
            If cert Is Nothing Then
                RaiseEvent LogMessage(Me, "Generazione certificato applicazione...")
                Await GenerateCertificateAsync()
            Else
                RaiseEvent LogMessage(Me, $"Certificato trovato: {cert.Subject}")
            End If

            AddHandler _appConfig.CertificateValidator.CertificateValidation, AddressOf OnValidation

            Return _appConfig
        End Function

        ''' <summary>
        ''' Genera un nuovo certificato self-signed per l'applicazione.
        ''' Il certificato precedente viene eliminato.
        ''' </summary>
        Public Async Function GenerateCertificateAsync() As Task(Of X509Certificate2)
            Dim certId = _appConfig.SecurityConfiguration.ApplicationCertificate

            ' Rimuovi vecchio certificato
            Dim oldCert = Await certId.FindAsync(True)
            If oldCert IsNot Nothing Then
                Using store As ICertificateStore = certId.OpenStore(Nothing)
                    Await store.DeleteAsync(oldCert.Thumbprint)
                End Using
            End If

            ' Genera nuovo certificato con CertificateBuilder API
            Dim domainNames As New List(Of String)
            domainNames.Add("localhost")

            Dim newCert = CertificateBuilder.Create(certId.SubjectName).
                SetNotBefore(DateTime.UtcNow.AddMonths(-1)).
                SetLifeTime(CertificateFactory.DefaultLifeTime).
                SetHashAlgorithm(HashAlgorithmName.SHA256).
                AddExtension(New X509SubjectAltNameExtension(_appConfig.ApplicationUri, domainNames)).
                SetRSAKeySize(CertificateFactory.DefaultKeySize).
                CreateForRSA()

            ' Aggiungi il certificato generato allo store
            Using store As ICertificateStore = certId.OpenStore(Nothing)
                Await store.AddAsync(newCert, Nothing)
            End Using

            RaiseEvent LogMessage(Me, $"Certificato generato: {newCert.Thumbprint}")
            Return newCert
        End Function

        ''' <summary>Ottiene il certificato applicazione corrente</summary>
        Public Async Function GetApplicationCertificateAsync() As Task(Of X509Certificate2)
            Return Await _appConfig.SecurityConfiguration.ApplicationCertificate.FindAsync(True)
        End Function

        ''' <summary>Aggiunge un certificato alla lista trusted</summary>
        Public Async Function TrustCertificateAsync(certificate As X509Certificate2) As Task
            Using store As ICertificateStore = _appConfig.SecurityConfiguration.TrustedPeerCertificates.OpenStore(Nothing)
                Await store.AddAsync(certificate, Nothing)
            End Using
            ' Rimuovi dai rejected se presente
            Using store As ICertificateStore = _appConfig.SecurityConfiguration.RejectedCertificateStore.OpenStore(Nothing)
                Await store.DeleteAsync(certificate.Thumbprint)
            End Using
        End Function

        ''' <summary>Ottiene tutti i certificati trusted</summary>
        Public Async Function GetTrustedCertificatesAsync() As Task(Of X509Certificate2Collection)
            Using store As ICertificateStore = _appConfig.SecurityConfiguration.TrustedPeerCertificates.OpenStore(Nothing)
                Return Await store.EnumerateAsync()
            End Using
        End Function

        ''' <summary>Ottiene tutti i certificati rifiutati</summary>
        Public Async Function GetRejectedCertificatesAsync() As Task(Of X509Certificate2Collection)
            Using store As ICertificateStore = _appConfig.SecurityConfiguration.RejectedCertificateStore.OpenStore(Nothing)
                Return Await store.EnumerateAsync()
            End Using
        End Function

        ''' <summary>Rimuove un certificato dallo store trusted</summary>
        Public Async Function RemoveTrustedAsync(thumbprint As String) As Task
            Using store As ICertificateStore = _appConfig.SecurityConfiguration.TrustedPeerCertificates.OpenStore(Nothing)
                Await store.DeleteAsync(thumbprint)
            End Using
        End Function

        ''' <summary>Importa un certificato da file nello store specificato</summary>
        Public Async Function ImportCertificateAsync(filePath As String, storeName As String) As Task
            Dim cert = X509CertificateLoader.LoadCertificateFromFile(filePath)
            Select Case storeName.ToLowerInvariant()
                Case "trusted"
                    Using store As ICertificateStore = _appConfig.SecurityConfiguration.TrustedPeerCertificates.OpenStore(Nothing)
                        Await store.AddAsync(cert, Nothing)
                    End Using
                Case "issuer"
                    Using store As ICertificateStore = _appConfig.SecurityConfiguration.TrustedIssuerCertificates.OpenStore(Nothing)
                        Await store.AddAsync(cert, Nothing)
                    End Using
            End Select
        End Function

        ''' <summary>Esporta un certificato in formato DER</summary>
        Public Sub ExportCertificate(certificate As X509Certificate2, filePath As String)
            File.WriteAllBytes(filePath, certificate.Export(X509ContentType.Cert))
        End Sub

        Private Sub OnValidation(sender As CertificateValidator, e As CertificateValidationEventArgs)
            If AutoAcceptUntrustedCertificates Then
                e.Accept = True
                Return
            End If
            Dim accept As Boolean = False
            RaiseEvent CertificateValidationRequired(e.Certificate, accept)
            e.Accept = accept
        End Sub

        Private Sub EnsureDirectory(path As String)
            If Not Directory.Exists(path) Then Directory.CreateDirectory(path)
        End Sub

    End Class

End Namespace
