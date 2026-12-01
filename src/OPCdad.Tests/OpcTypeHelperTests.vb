' Copyright (c) 2026 Triangle Corporation SRL. Autore: Marco Raineri.
' Software proprietario: uso e modifiche vietati senza accordo scritto. Vedi LICENSE.

Imports Xunit
Imports OPCdad.Helpers

Namespace OPCdad.Tests

    ''' <summary>
    ''' Test per OpcTypeHelper: verifica il mapping completo dei tipi Siemens -> CLR
    ''' e le funzioni di conversione.
    ''' </summary>
    Public Class OpcTypeHelperTests

        ' ========== ResolveAlias ==========

        <Fact>
        Public Sub ResolveAlias_BOOL_RestituisceNodeIdCorretto()
            Assert.Equal("i=1", OpcTypeHelper.ResolveAlias("BOOL"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_INT_RestituisceNodeIdCorretto()
            Assert.Equal("i=4", OpcTypeHelper.ResolveAlias("INT"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_UINT_RestituisceNodeIdCorretto()
            Assert.Equal("i=5", OpcTypeHelper.ResolveAlias("UINT"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_DINT_RestituisceNodeIdCorretto()
            Assert.Equal("i=6", OpcTypeHelper.ResolveAlias("DINT"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_UDINT_RestituisceNodeIdCorretto()
            Assert.Equal("i=7", OpcTypeHelper.ResolveAlias("UDINT"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_REAL_RestituisceNodeIdCorretto()
            Assert.Equal("i=10", OpcTypeHelper.ResolveAlias("REAL"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_USINT_RestituisceNodeIdCorretto()
            Assert.Equal("i=3", OpcTypeHelper.ResolveAlias("USINT"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_BYTE_SiemensCustom_RestituisceNodeIdCorretto()
            Assert.Equal("ns=1;i=3001", OpcTypeHelper.ResolveAlias("BYTE"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_WORD_RestituisceNodeIdCorretto()
            Assert.Equal("ns=1;i=3002", OpcTypeHelper.ResolveAlias("WORD"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_DWORD_RestituisceNodeIdCorretto()
            Assert.Equal("ns=1;i=3003", OpcTypeHelper.ResolveAlias("DWORD"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_TIME_RestituisceNodeIdCorretto()
            Assert.Equal("ns=1;i=3006", OpcTypeHelper.ResolveAlias("TIME"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_STRING_SiemensCustom_RestituisceNodeIdCorretto()
            Assert.Equal("ns=1;i=3014", OpcTypeHelper.ResolveAlias("STRING"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_CaseSensitive()
            ' Il mapping è case-sensitive per distinguere BYTE (Siemens ns=1;i=3001) da Byte (CLR i=3)
            Assert.Equal("i=1", OpcTypeHelper.ResolveAlias("BOOL"))
            Assert.Equal("i=3", OpcTypeHelper.ResolveAlias("Byte"))
            Assert.Equal("ns=1;i=3001", OpcTypeHelper.ResolveAlias("BYTE"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_NonAlias_RestituisceStringaOriginale()
            Assert.Equal("ns=2;i=123", OpcTypeHelper.ResolveAlias("ns=2;i=123"))
        End Sub

        <Fact>
        Public Sub ResolveAlias_LREAL_RestituisceDouble()
            Assert.Equal("i=11", OpcTypeHelper.ResolveAlias("LREAL"))
        End Sub

        ' ========== GetClrType ==========

        <Fact>
        Public Sub GetClrType_Boolean()
            Assert.Equal(GetType(Boolean), OpcTypeHelper.GetClrType("i=1"))
        End Sub

        <Fact>
        Public Sub GetClrType_Byte()
            Assert.Equal(GetType(Byte), OpcTypeHelper.GetClrType("i=3"))
        End Sub

        <Fact>
        Public Sub GetClrType_Int16()
            Assert.Equal(GetType(Int16), OpcTypeHelper.GetClrType("i=4"))
        End Sub

        <Fact>
        Public Sub GetClrType_UInt16()
            Assert.Equal(GetType(UInt16), OpcTypeHelper.GetClrType("i=5"))
        End Sub

        <Fact>
        Public Sub GetClrType_Int32()
            Assert.Equal(GetType(Int32), OpcTypeHelper.GetClrType("i=6"))
        End Sub

        <Fact>
        Public Sub GetClrType_UInt32()
            Assert.Equal(GetType(UInt32), OpcTypeHelper.GetClrType("i=7"))
        End Sub

        <Fact>
        Public Sub GetClrType_Single()
            Assert.Equal(GetType(Single), OpcTypeHelper.GetClrType("i=10"))
        End Sub

        <Fact>
        Public Sub GetClrType_Double()
            Assert.Equal(GetType(Double), OpcTypeHelper.GetClrType("i=11"))
        End Sub

        <Fact>
        Public Sub GetClrType_String()
            Assert.Equal(GetType(String), OpcTypeHelper.GetClrType("i=12"))
        End Sub

        <Fact>
        Public Sub GetClrType_SiemensBYTE()
            Assert.Equal(GetType(Byte), OpcTypeHelper.GetClrType("ns=1;i=3001"))
        End Sub

        <Fact>
        Public Sub GetClrType_SiemensWORD()
            Assert.Equal(GetType(UInt16), OpcTypeHelper.GetClrType("ns=1;i=3002"))
        End Sub

        <Fact>
        Public Sub GetClrType_SiemensDWORD()
            Assert.Equal(GetType(UInt32), OpcTypeHelper.GetClrType("ns=1;i=3003"))
        End Sub

        <Fact>
        Public Sub GetClrType_SiemensTIME()
            Assert.Equal(GetType(Int32), OpcTypeHelper.GetClrType("ns=1;i=3006"))
        End Sub

        <Fact>
        Public Sub GetClrType_SiemensSTRING()
            Assert.Equal(GetType(String), OpcTypeHelper.GetClrType("ns=1;i=3014"))
        End Sub

        <Fact>
        Public Sub GetClrType_Sconosciuto_RestituisceObject()
            Assert.Equal(GetType(Object), OpcTypeHelper.GetClrType("ns=99;i=99999"))
        End Sub

        ' ========== GetClrTypeFromAlias ==========

        <Fact>
        Public Sub GetClrTypeFromAlias_BOOL_RestituisceBoolean()
            Assert.Equal(GetType(Boolean), OpcTypeHelper.GetClrTypeFromAlias("BOOL"))
        End Sub

        <Fact>
        Public Sub GetClrTypeFromAlias_REAL_RestituisceSingle()
            Assert.Equal(GetType(Single), OpcTypeHelper.GetClrTypeFromAlias("REAL"))
        End Sub

        <Fact>
        Public Sub GetClrTypeFromAlias_DINT_RestituisceInt32()
            Assert.Equal(GetType(Int32), OpcTypeHelper.GetClrTypeFromAlias("DINT"))
        End Sub

        ' ========== ConvertToClr ==========

        <Fact>
        Public Sub ConvertToClr_BooleanTrue()
            Dim result = OpcTypeHelper.ConvertToClr("True", "i=1")
            Assert.IsType(Of Boolean)(result)
            Assert.True(CType(result, Boolean))
        End Sub

        <Fact>
        Public Sub ConvertToClr_BooleanFalse()
            Dim result = OpcTypeHelper.ConvertToClr("False", "i=1")
            Assert.False(CType(result, Boolean))
        End Sub

        <Fact>
        Public Sub ConvertToClr_Int16()
            Dim result = OpcTypeHelper.ConvertToClr("12345", "i=4")
            Assert.IsType(Of Int16)(result)
            Assert.Equal(CShort(12345), CType(result, Int16))
        End Sub

        <Fact>
        Public Sub ConvertToClr_UInt16()
            Dim result = OpcTypeHelper.ConvertToClr("65000", "i=5")
            Assert.IsType(Of UInt16)(result)
            Assert.Equal(CUShort(65000), CType(result, UInt16))
        End Sub

        <Fact>
        Public Sub ConvertToClr_Int32()
            Dim result = OpcTypeHelper.ConvertToClr("100000", "i=6")
            Assert.IsType(Of Int32)(result)
            Assert.Equal(100000, CType(result, Int32))
        End Sub

        <Fact>
        Public Sub ConvertToClr_Single()
            Dim result = OpcTypeHelper.ConvertToClr("3.14", "i=10")
            Assert.IsType(Of Single)(result)
            Assert.Equal(3.14F, CType(result, Single), 2)
        End Sub

        <Fact>
        Public Sub ConvertToClr_Double()
            Dim result = OpcTypeHelper.ConvertToClr("3.14159265", "i=11")
            Assert.IsType(Of Double)(result)
            Assert.Equal(3.14159265, CType(result, Double), 5)
        End Sub

        <Fact>
        Public Sub ConvertToClr_Byte()
            Dim result = OpcTypeHelper.ConvertToClr("255", "i=3")
            Assert.IsType(Of Byte)(result)
            Assert.Equal(CByte(255), CType(result, Byte))
        End Sub

        <Fact>
        Public Sub ConvertToClr_StringaVuota_RestituisceNothing()
            Assert.Null(OpcTypeHelper.ConvertToClr("", "i=1"))
        End Sub

        <Fact>
        Public Sub ConvertToClr_Nothing_RestituisceNothing()
            Assert.Null(OpcTypeHelper.ConvertToClr(Nothing, "i=1"))
        End Sub

        ' ========== GetFriendlyName ==========

        <Fact>
        Public Sub GetFriendlyName_Boolean()
            Dim name = OpcTypeHelper.GetFriendlyName("i=1")
            Assert.Equal("BOOL", name)
        End Sub

        <Fact>
        Public Sub GetFriendlyName_Int16()
            Dim name = OpcTypeHelper.GetFriendlyName("i=4")
            Assert.Contains("INT", name.ToUpper())
        End Sub

        <Fact>
        Public Sub GetFriendlyName_Single()
            Dim name = OpcTypeHelper.GetFriendlyName("i=10")
            Assert.Contains("REAL", name.ToUpper())
        End Sub

        <Fact>
        Public Sub GetFriendlyName_Sconosciuto_RestituisceNodeId()
            Assert.Equal("ns=99;i=99999", OpcTypeHelper.GetFriendlyName("ns=99;i=99999"))
        End Sub

        ' ========== IsScalarType ==========

        <Fact>
        Public Sub IsScalarType_TipiNoti_RestituisceTrue()
            Assert.True(OpcTypeHelper.IsScalarType("i=1"))
            Assert.True(OpcTypeHelper.IsScalarType("i=4"))
            Assert.True(OpcTypeHelper.IsScalarType("i=10"))
            Assert.True(OpcTypeHelper.IsScalarType("i=12"))
            Assert.True(OpcTypeHelper.IsScalarType("ns=1;i=3001"))
            Assert.True(OpcTypeHelper.IsScalarType("ns=1;i=3014"))
        End Sub

        <Fact>
        Public Sub IsScalarType_TipoSconosciuto_RestituisceFalse()
            Assert.False(OpcTypeHelper.IsScalarType("ns=99;i=99999"))
        End Sub

        ' ========== Copertura completa tipi Siemens ==========

        <Theory>
        <InlineData("BOOL", "i=1", "Boolean")>
        <InlineData("USINT", "i=3", "Byte")>
        <InlineData("INT", "i=4", "Int16")>
        <InlineData("UINT", "i=5", "UInt16")>
        <InlineData("DINT", "i=6", "Int32")>
        <InlineData("UDINT", "i=7", "UInt32")>
        <InlineData("REAL", "i=10", "Single")>
        <InlineData("LREAL", "i=11", "Double")>
        <InlineData("BYTE", "ns=1;i=3001", "Byte")>
        <InlineData("WORD", "ns=1;i=3002", "UInt16")>
        <InlineData("DWORD", "ns=1;i=3003", "UInt32")>
        <InlineData("TIME", "ns=1;i=3006", "Int32")>
        <InlineData("STRING", "ns=1;i=3014", "String")>
        Public Sub MappingCompletoSiemens(alias_ As String, expectedNodeId As String, expectedTypeName As String)
            ' Verifica alias -> NodeId
            Assert.Equal(expectedNodeId, OpcTypeHelper.ResolveAlias(alias_))

            ' Verifica NodeId -> tipo CLR
            Dim clrType = OpcTypeHelper.GetClrType(expectedNodeId)
            Assert.Equal(expectedTypeName, clrType.Name)
        End Sub

    End Class

End Namespace
