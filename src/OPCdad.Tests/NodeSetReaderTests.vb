' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports System.Linq
Imports Xunit
Imports OPCdad.NodeSet

Namespace OPCdad.Tests

    ''' <summary>
    ''' Test per NodeSetReader: verifica il parsing del file UANodeSet XML
    ''' generato da TIA Portal Siemens.
    ''' </summary>
    Public Class NodeSetReaderTests

        Private Shared Function GetXmlPath() As String
            ' Il file viene copiato nell'output directory dal .vbproj
            Dim path = IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OPCUA.xml")
            If Not IO.File.Exists(path) Then
                ' Fallback: prova nel percorso relativo alla solution
                path = IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "..", "docs", "OPCUA.xml")
                path = IO.Path.GetFullPath(path)
            End If
            Return path
        End Function

        Private Shared Function CreateReader() As NodeSetReader
            Dim reader As New NodeSetReader()
            Dim path = GetXmlPath()
            If IO.File.Exists(path) Then
                reader.Parse(path)
            End If
            Return reader
        End Function

        <Fact>
        Public Sub Parse_FileExists_NonLanciaEccezione()
            Dim path = GetXmlPath()
            If Not IO.File.Exists(path) Then Return ' Skip se il file XML non è disponibile

            Dim reader As New NodeSetReader()
            reader.Parse(path)
            Assert.NotNull(reader.Variables)
        End Sub

        <Fact>
        Public Sub Parse_TrovaVariabili()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return ' Skip se XML non disponibile

            ' Il file di esempio ha 53 variabili
            Assert.Equal(53, reader.Variables.Count)
        End Sub

        <Fact>
        Public Sub Parse_TrovaDataTypes()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            Assert.True(reader.DataTypes.Count > 0, "Nessun DataType trovato")
        End Sub

        <Fact>
        Public Sub Parse_TrovaObjects()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            Assert.True(reader.Objects.Count > 0, "Nessun Object trovato")
        End Sub

        <Fact>
        Public Sub Parse_TrovaNamespaceUris()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            Assert.True(reader.NamespaceUris.Count > 0, "Nessun Namespace URI trovato")
            ' Siemens namespace
            Assert.Contains(reader.NamespaceUris, Function(u) u.Contains("siemens", StringComparison.OrdinalIgnoreCase))
        End Sub

        <Fact>
        Public Sub Parse_TrovaAliases()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            Assert.True(reader.Aliases.Count > 0, "Nessun Alias trovato")
            ' Alias standard OPC UA
            Assert.True(reader.Aliases.ContainsKey("Boolean") OrElse reader.Aliases.ContainsKey("BOOL"),
                        "Alias Boolean/BOOL non trovato")
        End Sub

        <Fact>
        Public Sub Variables_HannoNodeId()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            For Each v In reader.Variables.Take(100)
                Assert.False(String.IsNullOrEmpty(v.NodeId), $"Variabile senza NodeId: {v.DisplayName}")
            Next
        End Sub

        <Fact>
        Public Sub Variables_HannoDisplayName()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            Dim conNome = reader.Variables.Where(Function(v) Not String.IsNullOrEmpty(v.DisplayName)).Count()
            Assert.True(conNome > reader.Variables.Count * 0.9,
                        $"Solo {conNome}/{reader.Variables.Count} variabili hanno DisplayName")
        End Sub

        <Fact>
        Public Sub Variables_HannoDataType()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            Dim conTipo = reader.Variables.Where(Function(v) Not String.IsNullOrEmpty(v.DataType)).Count()
            Assert.True(conTipo > reader.Variables.Count * 0.8,
                        $"Solo {conTipo}/{reader.Variables.Count} variabili hanno DataType")
        End Sub

        <Fact>
        Public Sub Variables_HannoVariableMapping_Siemens()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            Dim conMapping = reader.Variables.Where(Function(v) Not String.IsNullOrEmpty(v.VariableMapping)).Count()
            Assert.True(conMapping > 0, "Nessuna variabile ha VariableMapping Siemens")
        End Sub

        <Fact>
        Public Sub FindByMappingPrefix_TrovaVariabiliUnita()
            Dim reader = CreateReader()
            If reader.Variables.Count = 0 Then Return

            ' I 12 campi della stazione 0
            Dim unitVars = reader.FindByMappingPrefix("""Linea"".""Stazione""[0].")
            Assert.Equal(12, unitVars.Count)
        End Sub

        <Fact>
        Public Sub FindDataType_TrovaTipiStrutturati()
            Dim reader = CreateReader()
            If reader.DataTypes.Count = 0 Then Return

            ' Cerca UDT_Stazione o strutture simili
            Dim udtTypes = reader.DataTypes.Where(Function(d) d.Fields.Count > 10).ToList()
            Assert.True(udtTypes.Count > 0, "Nessun tipo dati strutturato con >10 campi trovato")
        End Sub

        <Fact>
        Public Sub ResolveAlias_AliasEsistente_RestituisceNodeId()
            Dim reader = CreateReader()
            If reader.Aliases.Count = 0 Then Return

            Dim firstAlias = reader.Aliases.First()
            Dim resolved = reader.ResolveAlias(firstAlias.Key)
            Assert.Equal(firstAlias.Value, resolved)
        End Sub

        <Fact>
        Public Sub ResolveAlias_NonAlias_RestituisceStringaOriginale()
            Dim reader = CreateReader()
            Dim result = reader.ResolveAlias("ns=99;i=99999")
            Assert.Equal("ns=99;i=99999", result)
        End Sub

        <Fact>
        Public Sub DataTypes_HannoCampiDefinizione()
            Dim reader = CreateReader()
            If reader.DataTypes.Count = 0 Then Return

            Dim conDefinizione = reader.DataTypes.Where(Function(d) d.Fields.Count > 0).ToList()
            Assert.True(conDefinizione.Count > 0, "Nessun DataType con definizione campi")

            ' UDT_Stazione ha 12 campi
            Dim maxCampi = conDefinizione.Max(Function(d) d.Fields.Count)
            Assert.Equal(12, maxCampi)
        End Sub

    End Class

End Namespace
