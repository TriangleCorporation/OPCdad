' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports System.IO

Namespace OPCdadApp.Config
    Public Class AppConfig

        ' Endpoint OPC UA
        Public Shared Property EndpointUrl As String = "opc.tcp://192.168.0.1:4840"

        ' Timeout sessione in millisecondi
        Public Shared Property SessionTimeout As Integer = 60000

        ' Nome applicazione OPC UA
        Public Shared Property ApplicationName As String = "OPCdadApp"

        ' URI applicazione per certificato
        Public Shared Property ApplicationUri As String = "urn:OPCdadApp"

        ' Intervallo KeepAlive in millisecondi
        Public Shared Property KeepAliveInterval As Integer = 5000

        ' Intervallo subscription in millisecondi
        Public Shared Property SubscriptionInterval As Integer = 1000

        ' Intervallo sampling per monitored items in millisecondi
        Public Shared Property SamplingInterval As Integer = 500

        ' Massimo nodi per lettura batch
        Public Shared Property MaxNodesPerRead As Integer = 500

        ' Periodo riconnessione in millisecondi
        Public Shared Property ReconnectPeriod As Integer = 10000

        ' Percorsi certificate store
        Public Shared Property CertificateStorePath As String
        Public Shared Property OwnCertsPath As String
        Public Shared Property OwnPrivatePath As String
        Public Shared Property TrustedCertsPath As String
        Public Shared Property IssuerCertsPath As String
        Public Shared Property RejectedCertsPath As String

        ' Percorso file XML NodeSet
        Public Shared Property NodeSetXmlPath As String

        ' Auto-accetta certificati non trusted (solo per test)
        Public Shared Property AutoAcceptCertificates As Boolean = True

        Public Shared Sub Initialize()
            Dim baseDir As String = AppDomain.CurrentDomain.BaseDirectory

            ' Percorsi certificati
            CertificateStorePath = Path.Combine(baseDir, "certificates")
            OwnCertsPath = Path.Combine(CertificateStorePath, "own", "certs")
            OwnPrivatePath = Path.Combine(CertificateStorePath, "own", "private")
            TrustedCertsPath = Path.Combine(CertificateStorePath, "trusted", "certs")
            IssuerCertsPath = Path.Combine(CertificateStorePath, "issuer", "certs")
            RejectedCertsPath = Path.Combine(CertificateStorePath, "rejected", "certs")

            ' Percorso XML
            NodeSetXmlPath = Path.Combine(baseDir, "OPCUA.xml")

            ' Crea le directory se non esistono
            EnsureDirectoryExists(OwnCertsPath)
            EnsureDirectoryExists(OwnPrivatePath)
            EnsureDirectoryExists(TrustedCertsPath)
            EnsureDirectoryExists(IssuerCertsPath)
            EnsureDirectoryExists(RejectedCertsPath)
        End Sub

        Private Shared Sub EnsureDirectoryExists(path As String)
            If Not Directory.Exists(path) Then
                Directory.CreateDirectory(path)
            End If
        End Sub

    End Class
End Namespace
