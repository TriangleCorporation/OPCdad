' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Opc.Ua

Namespace OPCdad.Helpers

    ''' <summary>
    ''' Helper per la conversione dei tipi dati OPC UA.
    ''' Mappa completa dei tipi Siemens TIA Portal (BOOL, INT, REAL, BYTE, WORD, DWORD, TIME, STRING)
    ''' ai tipi CLR corrispondenti.
    '''
    ''' IMPLEMENTAZIONE:
    ''' - Usare ResolveAlias() per convertire un alias XML Siemens (es. "BOOL") nel NodeId OPC UA
    ''' - Usare GetClrType() per ottenere il tipo CLR da un NodeId di tipo dati
    ''' - Usare ConvertToClr() per convertire una stringa nel tipo CLR corretto per scrittura
    ''' - Usare GetFriendlyName() per ottenere il nome leggibile del tipo
    ''' </summary>
    Public Class OpcTypeHelper

        ' Mappa alias Siemens -> NodeId stringa
        ' Mappa alias Siemens -> NodeId stringa (case-sensitive per evitare collisioni BYTE/Byte)
        Private Shared ReadOnly _aliasMap As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
            {"BOOL", "i=1"}, {"SByte", "i=2"}, {"USINT", "i=3"}, {"Byte", "i=3"},
            {"INT", "i=4"}, {"Int16", "i=4"}, {"UINT", "i=5"}, {"UInt16", "i=5"},
            {"DINT", "i=6"}, {"Int32", "i=6"}, {"UDINT", "i=7"}, {"UInt32", "i=7"},
            {"Int64", "i=8"}, {"UInt64", "i=9"}, {"REAL", "i=10"}, {"Float", "i=10"},
            {"LREAL", "i=11"}, {"Double", "i=11"}, {"String", "i=12"},
            {"BYTE", "ns=1;i=3001"}, {"WORD", "ns=1;i=3002"}, {"DWORD", "ns=1;i=3003"},
            {"LWORD", "ns=1;i=3004"}, {"S5TIME", "ns=1;i=3005"}, {"TIME", "ns=1;i=3006"},
            {"LTIME", "ns=1;i=3007"}, {"DATE", "ns=1;i=3008"}, {"TOD", "ns=1;i=3009"},
            {"LTOD", "ns=1;i=3010"}, {"DT", "ns=1;i=3011"}, {"STRING", "ns=1;i=3014"}
        }

        ' Mappa NodeId stringa -> Tipo CLR
        Private Shared ReadOnly _typeMap As New Dictionary(Of String, Type)(StringComparer.OrdinalIgnoreCase) From {
            {"i=1", GetType(Boolean)}, {"i=2", GetType(SByte)}, {"i=3", GetType(Byte)},
            {"i=4", GetType(Int16)}, {"i=5", GetType(UInt16)}, {"i=6", GetType(Int32)},
            {"i=7", GetType(UInt32)}, {"i=8", GetType(Int64)}, {"i=9", GetType(UInt64)},
            {"i=10", GetType(Single)}, {"i=11", GetType(Double)}, {"i=12", GetType(String)},
            {"ns=1;i=3001", GetType(Byte)}, {"ns=1;i=3002", GetType(UInt16)},
            {"ns=1;i=3003", GetType(UInt32)}, {"ns=1;i=3004", GetType(UInt64)},
            {"ns=1;i=3005", GetType(UInt16)}, {"ns=1;i=3006", GetType(Int32)},
            {"ns=1;i=3007", GetType(Int64)}, {"ns=1;i=3008", GetType(UInt16)},
            {"ns=1;i=3009", GetType(UInt32)}, {"ns=1;i=3010", GetType(UInt64)},
            {"ns=1;i=3011", GetType(Byte)}, {"ns=1;i=3014", GetType(String)}
        }

        ''' <summary>
        ''' Risolve un alias XML Siemens nel NodeId OPC UA corrispondente.
        ''' Se non è un alias, restituisce la stringa originale.
        ''' </summary>
        Public Shared Function ResolveAlias(aliasOrNodeId As String) As String
            Dim resolved As String = Nothing
            If _aliasMap.TryGetValue(aliasOrNodeId, resolved) Then Return resolved
            Return aliasOrNodeId
        End Function

        ''' <summary>
        ''' Restituisce il tipo CLR corrispondente a un NodeId di tipo dati.
        ''' </summary>
        Public Shared Function GetClrType(dataTypeNodeId As String) As Type
            Dim t As Type = Nothing
            If _typeMap.TryGetValue(dataTypeNodeId, t) Then Return t
            Return GetType(Object)
        End Function

        ''' <summary>
        ''' Restituisce il tipo CLR a partire da un alias Siemens.
        ''' </summary>
        Public Shared Function GetClrTypeFromAlias(alias_ As String) As Type
            Return GetClrType(ResolveAlias(alias_))
        End Function

        ''' <summary>
        ''' Converte una stringa nel tipo CLR appropriato per la scrittura OPC UA.
        ''' </summary>
        ''' <param name="valueString">Valore come stringa</param>
        ''' <param name="dataTypeNodeId">NodeId del tipo dati OPC UA</param>
        ''' <returns>Oggetto convertito nel tipo corretto</returns>
        Public Shared Function ConvertToClr(valueString As String, dataTypeNodeId As String) As Object
            If String.IsNullOrEmpty(valueString) Then Return Nothing
            Dim targetType = GetClrType(dataTypeNodeId)
            If targetType Is GetType(Boolean) Then
                Return Boolean.Parse(valueString)
            ElseIf targetType Is GetType(Single) Then
                Return Single.Parse(valueString, Globalization.CultureInfo.InvariantCulture)
            ElseIf targetType Is GetType(Double) Then
                Return Double.Parse(valueString, Globalization.CultureInfo.InvariantCulture)
            End If
            Return Convert.ChangeType(valueString, targetType, Globalization.CultureInfo.InvariantCulture)
        End Function

        ''' <summary>
        ''' Restituisce il nome leggibile del tipo dati (es. "BOOL", "INT", "REAL").
        ''' </summary>
        Public Shared Function GetFriendlyName(dataTypeNodeId As String) As String
            For Each kvp In _aliasMap
                If kvp.Value.Equals(dataTypeNodeId, StringComparison.OrdinalIgnoreCase) Then
                    Return kvp.Key
                End If
            Next
            Return dataTypeNodeId
        End Function

        ''' <summary>
        ''' Verifica se un NodeId rappresenta un tipo dati scalare (non strutturato).
        ''' </summary>
        Public Shared Function IsScalarType(dataTypeNodeId As String) As Boolean
            Return _typeMap.ContainsKey(dataTypeNodeId)
        End Function

    End Class

End Namespace
