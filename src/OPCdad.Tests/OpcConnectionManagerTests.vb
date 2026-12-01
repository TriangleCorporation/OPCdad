' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Xunit
Imports OPCdad.Connection

Namespace OPCdad.Tests

    ''' <summary>
    ''' Test per OpcConnectionManager: verifica proprietà, stato iniziale
    ''' e comportamento con server non raggiungibili.
    ''' </summary>
    Public Class OpcConnectionManagerTests

        ''' <summary>
        ''' Crea un OpcConnectionManager inizializzato per i test.
        ''' </summary>
        Private Shared Async Function CreateInitializedManager() As Task(Of Tuple(Of OpcConnectionManager, String))
            Dim tempPath = IO.Path.Combine(IO.Path.GetTempPath(), $"OPCdad_ConnTest_{Guid.NewGuid():N}")
            Dim certMgr As New Certificates.OpcCertificateManager() With {
                .ApplicationName = "OPCdad_ConnTest",
                .CertificateStorePath = tempPath,
                .AutoAcceptUntrustedCertificates = True
            }
            Dim appConfig = Await certMgr.InitializeAsync()
            Dim connMgr As New OpcConnectionManager(appConfig)
            Return Tuple.Create(connMgr, tempPath)
        End Function

        <Fact>
        Public Sub ProprietaDefault()
            ' Non possiamo creare senza ApplicationConfiguration, ma testiamo le proprietà
            ' dopo l'inizializzazione
        End Sub

        <Fact>
        Public Async Function InizialmenteNonConnesso() As Task
            Dim result = Await CreateInitializedManager()
            Dim connMgr = result.Item1
            Dim tempPath = result.Item2
            Try
                Assert.False(connMgr.IsConnected)
                Assert.Null(connMgr.Session)
            Finally
                connMgr.Dispose()
                If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
            End Try
        End Function

        <Fact>
        Public Async Function ProprietaDefaultCorretteDopoCreazione() As Task
            Dim result = Await CreateInitializedManager()
            Dim connMgr = result.Item1
            Dim tempPath = result.Item2
            Try
                Assert.Equal(10000, connMgr.ReconnectPeriod)
                Assert.Equal(5000, connMgr.KeepAliveInterval)
                Assert.Equal(CUInt(60000), connMgr.SessionTimeout)
            Finally
                connMgr.Dispose()
                If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
            End Try
        End Function

        <Fact>
        Public Async Function ProprietaImpostabili() As Task
            Dim result = Await CreateInitializedManager()
            Dim connMgr = result.Item1
            Dim tempPath = result.Item2
            Try
                connMgr.ReconnectPeriod = 20000
                connMgr.KeepAliveInterval = 10000
                connMgr.SessionTimeout = 120000

                Assert.Equal(20000, connMgr.ReconnectPeriod)
                Assert.Equal(10000, connMgr.KeepAliveInterval)
                Assert.Equal(CUInt(120000), connMgr.SessionTimeout)
            Finally
                connMgr.Dispose()
                If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
            End Try
        End Function

        <Fact>
        Public Async Function ConnectAsync_ServerInesistente_LanciaEccezione() As Task
            Dim result = Await CreateInitializedManager()
            Dim connMgr = result.Item1
            Dim tempPath = result.Item2
            Try
                Dim ex As Exception = Nothing
                Try
                    Await connMgr.ConnectAsync("opc.tcp://999.999.999.999:99999")
                Catch e As Exception
                    ex = e
                End Try
                Assert.NotNull(ex)
            Finally
                connMgr.Dispose()
                If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
            End Try
        End Function

        <Fact>
        Public Async Function DisconnectAsync_QuandoNonConnesso_NonLanciaEccezione() As Task
            Dim result = Await CreateInitializedManager()
            Dim connMgr = result.Item1
            Dim tempPath = result.Item2
            Try
                ' Disconnettere quando non connesso non deve lanciare eccezione
                Await connMgr.DisconnectAsync()
                Assert.False(connMgr.IsConnected)
            Finally
                connMgr.Dispose()
                If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
            End Try
        End Function

        <Fact>
        Public Async Function Dispose_NonLanciaEccezione() As Task
            Dim result = Await CreateInitializedManager()
            Dim connMgr = result.Item1
            Dim tempPath = result.Item2
            Try
                connMgr.Dispose()
                connMgr.Dispose() ' Secondo dispose non deve lanciare
            Finally
                If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
            End Try
        End Function

        <Fact>
        Public Async Function ImplementaIDisposable() As Task
            Dim result = Await CreateInitializedManager()
            Dim connMgr = result.Item1
            Dim tempPath = result.Item2
            Try
                Assert.IsAssignableFrom(Of IDisposable)(connMgr)
            Finally
                connMgr.Dispose()
                If IO.Directory.Exists(tempPath) Then IO.Directory.Delete(tempPath, True)
            End Try
        End Function

    End Class

End Namespace
