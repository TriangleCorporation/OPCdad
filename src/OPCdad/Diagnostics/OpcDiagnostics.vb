' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Opc.Ua
Imports Opc.Ua.Client

Namespace OPCdad.Diagnostics

    ''' <summary>
    ''' Diagnostica del server OPC UA.
    ''' Legge informazioni sullo stato del server, sessioni attive, performance e diagnostica.
    '''
    ''' IMPLEMENTAZIONE:
    ''' - Utilizza i nodi standard ServerStatus per ottenere informazioni
    ''' - GetServerStatus() restituisce stato, build info e uptim
    ''' - GetSessionDiagnostics() mostra le sessioni attive
    ''' - Utile per troubleshooting connessioni con PLC Siemens
    ''' </summary>
    Public Class OpcDiagnostics

        Private ReadOnly _session As Session

        Public Sub New(session As Session)
            _session = session
        End Sub

        ''' <summary>
        ''' Legge lo stato corrente del server OPC UA.
        ''' </summary>
        Public Function GetServerStatus() As ServerStatusInfo
            Dim info As New ServerStatusInfo()

            Try
                ' Server State
                Dim stateValue = _session.ReadValue(VariableIds.Server_ServerStatus_State)
                If stateValue.Value IsNot Nothing Then
                    info.State = CType(stateValue.Value, ServerState).ToString()
                End If

                ' Current Time
                Dim timeValue = _session.ReadValue(VariableIds.Server_ServerStatus_CurrentTime)
                If timeValue.Value IsNot Nothing Then
                    info.CurrentTime = CType(timeValue.Value, DateTime)
                End If

                ' Start Time
                Dim startValue = _session.ReadValue(VariableIds.Server_ServerStatus_StartTime)
                If startValue.Value IsNot Nothing Then
                    info.StartTime = CType(startValue.Value, DateTime)
                End If

                ' Build Info
                Try
                    Dim productName = _session.ReadValue(VariableIds.Server_ServerStatus_BuildInfo_ProductName)
                    info.ProductName = If(productName.Value?.ToString(), "")

                    Dim productUri = _session.ReadValue(VariableIds.Server_ServerStatus_BuildInfo_ProductUri)
                    info.ProductUri = If(productUri.Value?.ToString(), "")

                    Dim manufacturer = _session.ReadValue(VariableIds.Server_ServerStatus_BuildInfo_ManufacturerName)
                    info.ManufacturerName = If(manufacturer.Value?.ToString(), "")

                    Dim swVersion = _session.ReadValue(VariableIds.Server_ServerStatus_BuildInfo_SoftwareVersion)
                    info.SoftwareVersion = If(swVersion.Value?.ToString(), "")
                Catch
                    ' Alcuni server non espongono tutti i campi BuildInfo
                End Try

                ' Calcola uptime
                If info.StartTime <> DateTime.MinValue AndAlso info.CurrentTime <> DateTime.MinValue Then
                    info.Uptime = info.CurrentTime - info.StartTime
                End If

            Catch ex As Exception
                info.ErrorMessage = ex.Message
            End Try

            Return info
        End Function

        ''' <summary>
        ''' Legge informazioni sulla sessione corrente.
        ''' </summary>
        Public Function GetCurrentSessionInfo() As SessionInfo
            Return New SessionInfo() With {
                .SessionId = _session.SessionId.ToString(),
                .SessionName = _session.SessionName,
                .Endpoint = _session.Endpoint.EndpointUrl,
                .SecurityMode = _session.Endpoint.SecurityMode.ToString(),
                .SecurityPolicy = _session.Endpoint.SecurityPolicyUri,
                .Timeout = _session.SessionTimeout,
                .MaxRequestAge = _session.OperationTimeout
            }
        End Function

        ''' <summary>
        ''' Verifica la raggiungibilità del server leggendo il ServerState.
        ''' </summary>
        Public Function PingServer() As Boolean
            Try
                Dim result = _session.ReadValue(VariableIds.Server_ServerStatus_State)
                Return StatusCode.IsGood(result.StatusCode)
            Catch
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Legge i namespace URI registrati sul server.
        ''' </summary>
        Public Function GetNamespaceTable() As List(Of String)
            Dim result As New List(Of String)
            Try
                Dim nsArray = _session.ReadValue(VariableIds.Server_NamespaceArray)
                If nsArray.Value IsNot Nothing Then
                    Dim uris = CType(nsArray.Value, String())
                    result.AddRange(uris)
                End If
            Catch
            End Try
            Return result
        End Function

    End Class

    ''' <summary>Informazioni sullo stato del server</summary>
    Public Class ServerStatusInfo
        Public Property State As String = ""
        Public Property CurrentTime As DateTime
        Public Property StartTime As DateTime
        Public Property Uptime As TimeSpan
        Public Property ProductName As String = ""
        Public Property ProductUri As String = ""
        Public Property ManufacturerName As String = ""
        Public Property SoftwareVersion As String = ""
        Public Property ErrorMessage As String = ""
    End Class

    ''' <summary>Informazioni sulla sessione corrente</summary>
    Public Class SessionInfo
        Public Property SessionId As String = ""
        Public Property SessionName As String = ""
        Public Property Endpoint As String = ""
        Public Property SecurityMode As String = ""
        Public Property SecurityPolicy As String = ""
        Public Property Timeout As Double
        Public Property MaxRequestAge As Integer
    End Class

End Namespace
