' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Namespace OPCdadApp.Utils

    Public Enum LogLevel
        Debug
        Info
        Warning
        [Error]
    End Enum

    Public Class LogEntry
        Public Property Timestamp As DateTime
        Public Property Level As LogLevel
        Public Property Message As String

        Public Overrides Function ToString() As String
            Return $"[{Timestamp:HH:mm:ss.fff}] [{Level}] {Message}"
        End Function
    End Class

    Public Class Logger

        Public Shared Event LogMessage(entry As LogEntry)

        Public Shared Sub Debug(message As String)
            RaiseLog(LogLevel.Debug, message)
        End Sub

        Public Shared Sub Info(message As String)
            RaiseLog(LogLevel.Info, message)
        End Sub

        Public Shared Sub Warning(message As String)
            RaiseLog(LogLevel.Warning, message)
        End Sub

        Public Shared Sub [Error](message As String)
            RaiseLog(LogLevel.Error, message)
        End Sub

        Public Shared Sub [Error](message As String, ex As Exception)
            RaiseLog(LogLevel.Error, $"{message}: {ex.Message}")
        End Sub

        Private Shared Sub RaiseLog(level As LogLevel, message As String)
            Dim entry As New LogEntry With {
                .Timestamp = DateTime.Now,
                .Level = level,
                .Message = message
            }
            RaiseEvent LogMessage(entry)
        End Sub

    End Class
End Namespace
