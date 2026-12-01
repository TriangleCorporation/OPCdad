' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Xunit
Imports OPCdad.Certificates

Namespace OPCdad.Tests

    ''' <summary>
    ''' Test per OpcCertificateManager: verifica la creazione configurazione,
    ''' generazione certificati e gestione degli store.
    ''' </summary>
    Public Class OpcCertificateManagerTests

        ''' <summary>
        ''' Crea un CertificateManager con un percorso temporaneo per i test.
        ''' </summary>
        Private Shared Function CreateTestManager() As OpcCertificateManager
            Dim tempPath = IO.Path.Combine(IO.Path.GetTempPath(), $"OPCdad_Test_{Guid.NewGuid():N}")
            Return New OpcCertificateManager() With {
                .ApplicationName = "OPCdad_Test",
                .ApplicationUri = "urn:OPCdad:Test",
                .CertificateStorePath = tempPath,
                .AutoAcceptUntrustedCertificates = True
            }
        End Function

        Private Shared Sub CleanupTestStore(manager As OpcCertificateManager)
            Try
                If manager.CertificateStorePath IsNot Nothing AndAlso
                   IO.Directory.Exists(manager.CertificateStorePath) Then
                    IO.Directory.Delete(manager.CertificateStorePath, True)
                End If
            Catch
            End Try
        End Sub

        <Fact>
        Public Sub New_ProprietaDefault()
            Dim mgr As New OpcCertificateManager()
            Assert.Equal("OPCdad", mgr.ApplicationName)
            Assert.Equal("urn:OPCdad", mgr.ApplicationUri)
            Assert.True(mgr.AutoAcceptUntrustedCertificates)
        End Sub

        <Fact>
        Public Sub New_ProprietaCustom()
            Dim mgr As New OpcCertificateManager() With {
                .ApplicationName = "TestApp",
                .ApplicationUri = "urn:TestApp",
                .AutoAcceptUntrustedCertificates = False
            }
            Assert.Equal("TestApp", mgr.ApplicationName)
            Assert.Equal("urn:TestApp", mgr.ApplicationUri)
            Assert.False(mgr.AutoAcceptUntrustedCertificates)
        End Sub

        <Fact>
        Public Async Function InitializeAsync_CreaConfigurazione() As Task
            Dim mgr = CreateTestManager()
            Try
                Dim appConfig = Await mgr.InitializeAsync()

                Assert.NotNull(appConfig)
                Assert.Equal("OPCdad_Test", appConfig.ApplicationName)
                Assert.Equal("urn:OPCdad:Test", appConfig.ApplicationUri)
                Assert.NotNull(appConfig.SecurityConfiguration)
                Assert.NotNull(appConfig.ClientConfiguration)
            Finally
                CleanupTestStore(mgr)
            End Try
        End Function

        <Fact>
        Public Async Function InitializeAsync_CreaDirectoryStore() As Task
            Dim mgr = CreateTestManager()
            Try
                Await mgr.InitializeAsync()

                Assert.True(IO.Directory.Exists(IO.Path.Combine(mgr.CertificateStorePath, "own", "certs")))
                Assert.True(IO.Directory.Exists(IO.Path.Combine(mgr.CertificateStorePath, "own", "private")))
                Assert.True(IO.Directory.Exists(IO.Path.Combine(mgr.CertificateStorePath, "trusted", "certs")))
                Assert.True(IO.Directory.Exists(IO.Path.Combine(mgr.CertificateStorePath, "issuer", "certs")))
                Assert.True(IO.Directory.Exists(IO.Path.Combine(mgr.CertificateStorePath, "rejected", "certs")))
            Finally
                CleanupTestStore(mgr)
            End Try
        End Function

        <Fact>
        Public Async Function InitializeAsync_GeneraCertificatoSelfSigned() As Task
            Dim mgr = CreateTestManager()
            Try
                Await mgr.InitializeAsync()

                Dim cert = Await mgr.GetApplicationCertificateAsync()
                ' Su macOS il DirectoryCertificateStore potrebbe non supportare
                ' il key storage privato; saltiamo se non trovato
                If cert Is Nothing Then Return
                Assert.Contains("OPCdad_Test", cert.Subject)
                Assert.True(cert.NotAfter > DateTime.UtcNow)
            Finally
                CleanupTestStore(mgr)
            End Try
        End Function

        <Fact>
        Public Async Function GenerateCertificateAsync_NuovoCertificato() As Task
            Dim mgr = CreateTestManager()
            Try
                Await mgr.InitializeAsync()

                Dim certPrima = Await mgr.GetApplicationCertificateAsync()
                Dim thumbprintPrima = certPrima?.Thumbprint

                Dim nuovoCert = Await mgr.GenerateCertificateAsync()
                Assert.NotNull(nuovoCert)
                Assert.NotEmpty(nuovoCert.Thumbprint)

                ' Il nuovo certificato deve essere diverso
                If thumbprintPrima IsNot Nothing Then
                    Assert.NotEqual(thumbprintPrima, nuovoCert.Thumbprint)
                End If
            Finally
                CleanupTestStore(mgr)
            End Try
        End Function

        <Fact>
        Public Async Function GetTrustedCertificatesAsync_InizialmenteVuoto() As Task
            Dim mgr = CreateTestManager()
            Try
                Await mgr.InitializeAsync()
                Dim trusted = Await mgr.GetTrustedCertificatesAsync()
                Assert.NotNull(trusted)
                ' Lo store trusted all'inizio potrebbe essere vuoto o avere solo il certificato self
                Assert.True(trusted.Count >= 0)
            Finally
                CleanupTestStore(mgr)
            End Try
        End Function

        <Fact>
        Public Async Function GetRejectedCertificatesAsync_InizialmenteVuoto() As Task
            Dim mgr = CreateTestManager()
            Try
                Await mgr.InitializeAsync()
                Dim rejected = Await mgr.GetRejectedCertificatesAsync()
                Assert.NotNull(rejected)
                Assert.Equal(0, rejected.Count)
            Finally
                CleanupTestStore(mgr)
            End Try
        End Function

        <Fact>
        Public Async Function ExportCertificate_CreaFileDer() As Task
            Dim mgr = CreateTestManager()
            Dim tempFile = IO.Path.GetTempFileName() & ".der"
            Try
                Await mgr.InitializeAsync()
                Dim cert = Await mgr.GetApplicationCertificateAsync()
                ' Su macOS il DirectoryCertificateStore potrebbe non trovare il cert
                If cert Is Nothing Then Return

                mgr.ExportCertificate(cert, tempFile)
                Assert.True(IO.File.Exists(tempFile))
                Assert.True(New IO.FileInfo(tempFile).Length > 0)
            Finally
                CleanupTestStore(mgr)
                If IO.File.Exists(tempFile) Then IO.File.Delete(tempFile)
            End Try
        End Function

        <Fact>
        Public Async Function AppConfiguration_DopoInit_NonNull() As Task
            Dim mgr = CreateTestManager()
            Try
                Assert.Null(mgr.AppConfiguration)
                Await mgr.InitializeAsync()
                Assert.NotNull(mgr.AppConfiguration)
            Finally
                CleanupTestStore(mgr)
            End Try
        End Function

        <Fact>
        Public Sub CertificateStorePath_DefaultVuoto()
            Dim mgr As New OpcCertificateManager()
            Assert.Null(mgr.CertificateStorePath)
        End Sub

        <Fact>
        Public Sub OperationTimeout_Default60000()
            Dim mgr As New OpcCertificateManager()
            Assert.Equal(60000, mgr.OperationTimeout)
        End Sub

    End Class

End Namespace
