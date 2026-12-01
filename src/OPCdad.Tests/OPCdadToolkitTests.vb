' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Xunit
Imports OPCdad

Namespace OPCdad.Tests

    ''' <summary>
    ''' Test per OPCdadToolkit: verifica la classe facade principale
    ''' con inizializzazione, proprietà e ciclo di vita.
    ''' </summary>
    Public Class OPCdadToolkitTests

        <Fact>
        Public Sub New_ProprietaDefault()
            Using toolkit As New OPCdadToolkit()
                Assert.Equal("OPCdad", toolkit.ApplicationName)
                Assert.Equal("urn:OPCdad", toolkit.ApplicationUri)
                Assert.True(toolkit.AutoAcceptCertificates)
                Assert.False(toolkit.IsConnected)
            End Using
        End Sub

        <Fact>
        Public Sub New_ProprietaCustom()
            Using toolkit As New OPCdadToolkit()
                toolkit.ApplicationName = "TestApp"
                toolkit.ApplicationUri = "urn:TestApp"
                toolkit.AutoAcceptCertificates = False

                Assert.Equal("TestApp", toolkit.ApplicationName)
                Assert.Equal("urn:TestApp", toolkit.ApplicationUri)
                Assert.False(toolkit.AutoAcceptCertificates)
            End Using
        End Sub

        <Fact>
        Public Sub PrimaInit_ComponentiNull()
            Using toolkit As New OPCdadToolkit()
                Assert.Null(toolkit.Browser)
                Assert.Null(toolkit.Reader)
                Assert.Null(toolkit.SubscriptionManager)
                Assert.Null(toolkit.Diagnostics)
                Assert.Null(toolkit.CertificateManager)
            End Using
        End Sub

        <Fact>
        Public Async Function InitializeAsync_CreaCertificateManager() As Task
            Dim tempPath = IO.Path.Combine(IO.Path.GetTempPath(), $"OPCdad_ToolkitTest_{Guid.NewGuid():N}")
            Using toolkit As New OPCdadToolkit()
                toolkit.ApplicationName = "OPCdad_ToolkitTest"
                toolkit.CertificateStorePath = tempPath
                Try
                    Await toolkit.InitializeAsync()
                    Assert.NotNull(toolkit.CertificateManager)
                Finally
                    If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
                End Try
            End Using
        End Function

        <Fact>
        Public Async Function InitializeAsync_DopoInit_NonConnesso() As Task
            Dim tempPath = IO.Path.Combine(IO.Path.GetTempPath(), $"OPCdad_ToolkitTest_{Guid.NewGuid():N}")
            Using toolkit As New OPCdadToolkit()
                toolkit.CertificateStorePath = tempPath
                Try
                    Await toolkit.InitializeAsync()
                    Assert.False(toolkit.IsConnected)
                    ' Browser/Reader/etc. sono ancora Nothing perché non connesso
                    Assert.Null(toolkit.Browser)
                    Assert.Null(toolkit.Reader)
                Finally
                    If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
                End Try
            End Using
        End Function

        <Fact>
        Public Sub Dispose_NonLanciaEccezione()
            Dim toolkit As New OPCdadToolkit()
            toolkit.Dispose() ' Non deve lanciare eccezioni
        End Sub

        <Fact>
        Public Sub Dispose_Multiplo_NonLanciaEccezione()
            Dim toolkit As New OPCdadToolkit()
            toolkit.Dispose()
            toolkit.Dispose() ' Secondo dispose non deve lanciare
        End Sub

        <Fact>
        Public Async Function ConnectAsync_ServerInesistente_LanciaEccezione() As Task
            Dim tempPath = IO.Path.Combine(IO.Path.GetTempPath(), $"OPCdad_ToolkitTest_{Guid.NewGuid():N}")
            Using toolkit As New OPCdadToolkit()
                toolkit.CertificateStorePath = tempPath
                Try
                    Await toolkit.InitializeAsync()

                    ' Tentativo di connessione a un server inesistente
                    Dim ex As Exception = Nothing
                    Try
                        Await toolkit.ConnectAsync("opc.tcp://999.999.999.999:99999")
                    Catch e As Exception
                        ex = e
                    End Try
                    Assert.NotNull(ex)
                Finally
                    If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
                End Try
            End Using
        End Function

        <Fact>
        Public Sub CertificateStorePath_ImpostabilePreInit()
            Using toolkit As New OPCdadToolkit()
                toolkit.CertificateStorePath = "/tmp/test_certs"
                Assert.Equal("/tmp/test_certs", toolkit.CertificateStorePath)
            End Using
        End Sub

        <Fact>
        Public Sub ImplementaIDisposable()
            Dim toolkit As New OPCdadToolkit()
            Assert.IsAssignableFrom(Of IDisposable)(toolkit)
            toolkit.Dispose()
        End Sub

    End Class

End Namespace
