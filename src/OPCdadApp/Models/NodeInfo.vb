' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Opc.Ua

Namespace OPCdadApp.Models

    Public Class NodeInfo

        Public Property NodeIdString As String
        Public Property BrowseName As String
        Public Property DisplayName As String
        Public Property DataType As String
        Public Property AccessLevel As Byte
        Public Property VariableMapping As String
        Public Property ParentNodeId As String
        Public Property Children As New List(Of NodeInfo)
        Public Property IsArray As Boolean
        Public Property ArrayDimensions As String
        Public Property ValueRank As Integer = -1

        Public ReadOnly Property OpcNodeId As NodeId
            Get
                If String.IsNullOrEmpty(NodeIdString) Then Return Nothing
                Try
                    Return NodeId.Parse(NodeIdString)
                Catch
                    Return Nothing
                End Try
            End Get
        End Property

        Public ReadOnly Property IsReadable As Boolean
            Get
                Return (AccessLevel And &H1) <> 0
            End Get
        End Property

        Public ReadOnly Property IsWritable As Boolean
            Get
                Return (AccessLevel And &H2) <> 0
            End Get
        End Property

        Public Overrides Function ToString() As String
            Return $"{DisplayName} ({NodeIdString})"
        End Function

    End Class

End Namespace
