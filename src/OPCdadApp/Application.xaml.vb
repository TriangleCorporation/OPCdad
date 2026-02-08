Imports System.Windows
Imports OPCdadApp.Config

Namespace OPCdadApp

    Partial Public Class App
        Inherits Application

        Protected Overrides Sub OnStartup(e As StartupEventArgs)
            MyBase.OnStartup(e)
            AppConfig.Initialize()
        End Sub

    End Class

End Namespace
