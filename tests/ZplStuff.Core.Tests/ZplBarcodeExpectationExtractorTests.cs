using Xunit;

namespace ZplStuff.Core.Tests;

public sealed class ZplBarcodeExpectationExtractorTests
{
    [Fact]
    public void Extract_Code128Field_ReturnsExpectedValue()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^FO20,20^BCN,100,Y,N,N^FDABC123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("BC", expectation.Command);
        Assert.Equal("ABC123", expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_QrField_RemovesQrErrorCorrectionPrefix()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^FO20,20^BQ,2,10^FDLA,HELLO123^FS^XZ");

        Assert.Equal("HELLO123", Assert.Single(result).Value);

        var highCorrection = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BQ,2,10^FDHA,HELLO123^FS^XZ");
        Assert.Equal("HELLO123", Assert.Single(highCorrection).Value);
    }

    [Theory]
    [InlineData("B8", "1234567", "12345670")]
    [InlineData("BE", "123456789012", "1234567890128")]
    [InlineData("BU", "12345678901", "123456789012")]
    public void Extract_GtinWithoutCheckDigit_AddsCalculatedCheckDigit(
        string command, string input, string expected)
    {
        var zpl = "^XA^" + command + "N,100,Y,N^FD" + input + "^FS^XZ";

        var result = ZplBarcodeExpectationExtractor.Extract(zpl);

        Assert.Equal(expected, Assert.Single(result).Value);
    }

    [Theory]
    [InlineData("^FD>;123456", "123456")]
    [InlineData("^FD>:ABC", "ABC")]
    [InlineData("^FD>9ABC>51234>6XYZ>7GHI", "ABC1234XYZGHI")]
    [InlineData("^FD>8ABC", "\u001dABC")]
    [InlineData("^FD>0ABC", ">ABC")]
    [InlineData("^FD>=ABC", "~ABC")]
    public void Extract_Code128SubsetAndSupportedInvocationCodes_NormalizesData(
        string fieldData, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N" + fieldData + "^FS^XZ");

        Assert.Equal(expected, Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_Code128IncompleteInvocation_RemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N^FDABC>^FS^XZ");

        Assert.Contains("incomplete invocation", Assert.Single(result).Limitation ?? string.Empty);
    }

    [Theory]
    [InlineData("^BCN,100,Y,N,N^FD>1ABC^FS")]
    [InlineData("^BCN,100,Y,N,N^FDABC>;123456^FS")]
    [InlineData("^BCN,100,Y,N,N,A^FD123456^FS")]
    [InlineData("^BCN,100,Y,N,N,U^FD123456^FS")]
    [InlineData("^BCN,100,Y,N,N,D^FD123456^FS")]
    public void Extract_Code128UnsupportedInvocationOrMode_RemainsInconclusive(string field)
    {
        var result = ZplBarcodeExpectationExtractor.Extract("^XA" + field + "^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("Code 128", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_ControlPrefixedFieldCommands_DoNotBecomeBarcodeDataOrTerminators()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N~FDDECOY~FS^FDREAL_VALUE^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("REAL_VALUE", expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_ControlPrefixedFs_DoesNotHideEarlierHexIndicator()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^FH_~FS^BCN,100,Y,N,N^FDABC_2D123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("ABC-123", expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_ControlPrefixedCt_DoesNotChangeHexIndicatorPrefixValidation()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N~CT#^FH_^FDABC_2D123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("ABC-123", expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_MultipleBarcodes_ReturnsEachExpectedValue()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N^FDONE^FS^FO10,150^BQN,2,5^FDLA,TWO^FS^XZ");

        Assert.Equal(["ONE", "TWO"], result.Select(item => item.Value));
    }

    [Theory]
    [InlineData("^FH^FDABC_2D123", "ABC-123")]
    [InlineData("^FH_^FDABC_2D123", "ABC-123")]
    [InlineData("^FH\\^FDABC\\2D123", "ABC-123")]
    public void Extract_HexadecimalFieldEncoding_DecodesAsciiBytes(
        string fieldCommands, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N" + fieldCommands + "^FS^XZ");

        Assert.Equal(expected, Assert.Single(result).Value);
    }

    [Theory]
    [InlineData("ABC_GZ123", "malformed hexadecimal escape")]
    [InlineData("ABC_2", "incomplete hexadecimal escape")]
    public void Extract_HexadecimalFieldEncoding_MalformedEscapesRemainInconclusive(
        string fieldValue, string expectedLimitation)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N^FH_^FD" + fieldValue + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains(expectedLimitation, expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_IndicatorBeforeBarcodeAppliesToField()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^FH_^BCN,100,Y,N,N^FDABC_2D123^FS^XZ");

        Assert.Equal("ABC-123", Assert.Single(result).Value);
    }

    [Theory]
    [InlineData("^CC! !XA!BCN,100,Y,N,N!FH!!FDABC!2D123!FS!XZ")]
    [InlineData("^CT#^XA^BCN,100,Y,N,N^FH#^FDABC#2D123^FS^XZ")]
    public void Extract_HexadecimalFieldEncoding_RejectsCommandPrefixCollision(string zpl)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(zpl);

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("conflicts", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_UsesControlPrefixDeclaredBeforeLabel()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^CT#^XA^BCN,100,Y,N,N^FH#^FDABC#2D123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("conflicts", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_AllowsFormerDefaultPrefixWhenBothPrefixesChange()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^CC!!CT# !XA!BCN,100,Y,N,N!FH~!FDABC~2D123!FS!XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("ABC-123", expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_NonAsciiByteRemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N^FH_^FDABC_E9123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("non-ASCII", expectation.Limitation ?? string.Empty);
    }

    [Theory]
    [InlineData(0, "#0@[¢]^'{|}~")]
    [InlineData(1, "#0@¼¢¾^'¼½¾~")]
    [InlineData(2, "£0@[¢]^'{|}~")]
    [InlineData(3, "£0§[¦]^'{¦}~")]
    [InlineData(4, "#0@ÆØÅ^'æøå~")]
    [InlineData(5, "Ü0ÉÄÖÅÜéäöåü")]
    [InlineData(6, "#0§ÄÖÜ^'äöüß")]
    [InlineData(7, "£0à[ç]^'é|ùè")]
    [InlineData(8, "#0àáçêîôéùèù")]
    [InlineData(9, "£0§[çé^'ùàòè")]
    [InlineData(10, "#0§ìÑ¿^'{ñç~")]
    [InlineData(11, "£0ÉÄÖÜ^'äëïö")]
    [InlineData(12, "#0@[¥]^'{|}~")]
    public void Extract_HexadecimalFieldEncoding_Ci0ToCi12ApplyZebraNationalOverrides(
        int characterSet, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI" + characterSet + "^BCN,100,Y,N,N^FH_^FD_23_30_40_5B_5C_5D_5E_60_7B_7C_7D_7E^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal(expected, expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_CiNationalSetsRetainCodePage850ExtendedBytes()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI2^BCN,100,Y,N,N^FH_^FDCAF_82^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("CAFé", expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_CustomCiRemappingRemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI0,21,36^BCN,100,Y,N,N^FH_^FD_5B^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("not yet compared", expectation.Limitation ?? string.Empty);
    }

    [Theory]
    [InlineData(31, "A5", "Ą")]
    [InlineData(33, "C0", "А")]
    [InlineData(34, "C1", "Α")]
    [InlineData(35, "D0", "Ğ")]
    [InlineData(36, "E0", "א")]
    public void Extract_HexadecimalFieldEncoding_Ci31AndCi33ToCi36DecodeDocumentedCodePages(
        int characterSet, string encodedByte, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI" + characterSet + "^BCN,100,Y,N,N^FH_^FDVALUE_" + encodedByte + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("VALUE" + expected, expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_Ci33UndefinedByteRemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI33^BCN,100,Y,N,N^FH_^FDVALUE_98^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("undefined or invalid byte", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_Ci28DecodesUtf8Bytes()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^CI28^XA^BCN,100,Y,N,N^FH_^FDPRICE_E2_82_AC123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("PRICE€123", expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Theory]
    [InlineData(29, "004100420043002D003100320033", "ABC-123")]
    [InlineData(30, "4100420043002D00310032003300", "ABC-123")]
    public void Extract_HexadecimalFieldEncoding_Ci29AndCi30DecodeUtf16(
        int characterSet, string encoded, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI" + characterSet + "^BCN,100,Y,N,N^FH_^FD" + encoded
            .Chunk(2).Select(pair => "_" + new string(pair)).Aggregate(string.Empty, (left, right) => left + right)
            + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal(expected, expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Theory]
    [InlineData(29, "004100")]
    [InlineData(29, "D800")]
    [InlineData(30, "410000D8")]
    public void Extract_HexadecimalFieldEncoding_InvalidUtf16RemainsInconclusive(
        int characterSet, string encoded)
    {
        var field = string.Concat(encoded.Chunk(2).Select(pair => "_" + new string(pair)));
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI" + characterSet + "^BCN,100,Y,N,N^FH_^FD" + field + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("UTF-16", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_InvalidCi28Utf8RemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI28^BCN,100,Y,N,N^FH_^FDABC_E2_82^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("invalid UTF-8", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_Ci13DecodesCodePage850()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI13^BCN,100,Y,N,N^FH_^FDCAF_82^FS^XZ");

        Assert.Equal("CAFé", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_Ci27DecodesWindows1252()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI27^BCN,100,Y,N,N^FH_^FDEUR_80^FS^XZ");

        Assert.Equal("EUR€", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_UndefinedWindows1252ByteRemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI27^BCN,100,Y,N,N^FH_^FDABC_81^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("undefined Windows-1252", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_UnsupportedCharacterSetRemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI31^BCN,100,Y,N,N^FH_^FDABC_E9123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("active ^CI code page is not yet compared", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_FieldWithoutHexIndicator_DoesNotDecodeUnderscoreText()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N^FDABC_2D123^FS^XZ");

        Assert.Equal("ABC_2D123", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_VariableFieldData_ReportsLimitation()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N^FVORDER^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("^FV", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_BarcodeWithoutData_ReportsLimitation()
    {
        var result = ZplBarcodeExpectationExtractor.Extract("^XA^BCN,100,Y,N,N^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.NotNull(expectation.Limitation);
    }

    [Fact]
    public void Extract_MultipleLabels_SelectsOnlyRequestedLabel()
    {
        const string zpl = "^XA^BCN,100,Y,N,N^FDLABEL_ONE^FS^XZ^XA^BQN,2,5^FDLA,LABEL_TWO^FS^XZ";

        var first = ZplBarcodeExpectationExtractor.Extract(zpl, 0);
        var second = ZplBarcodeExpectationExtractor.Extract(zpl, 1);

        Assert.Equal("LABEL_ONE", Assert.Single(first).Value);
        Assert.Equal("LABEL_TWO", Assert.Single(second).Value);
        Assert.Empty(ZplBarcodeExpectationExtractor.Extract(zpl, 2));
    }

    [Fact]
    public void Extract_CustomCommandPrefixDeclaredBeforeLabel_ExtractsBarcodeValue()
    {
        const string zpl = "^CC! !XA!FO20,20!BCN,100,Y,N,N!FDABC123!FS!XZ";

        var result = ZplBarcodeExpectationExtractor.Extract(zpl);

        Assert.Equal("ABC123", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_NegativeLabelIndex_RejectsRequest()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ZplBarcodeExpectationExtractor.Extract("^XA^XZ", -1));
    }

    [Fact]
    public void Extract_UnsupportedBarcodeCommand_ReportsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B1N,100,Y,N^FD123456^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("not yet compared", expectation.Limitation ?? string.Empty);
    }

    [Theory]
    [InlineData("1200000123", "01212309")]
    [InlineData("1230000045", "01234531")]
    [InlineData("1234000006", "01234640")]
    [InlineData("1234500008", "01234589")]
    public void Extract_UpcECommand_CompressesValidFullUpcAData(
        string input, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD" + input + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal(expected, expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_UpcECommand_MatchesGs1ZeroSuppressionExample()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD1234500005^FS^XZ");

        Assert.Equal("01234558", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_UpcECommand_RejectsInvalidZeroSuppressionPayloadAsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD1234500004^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.NotNull(expectation.Limitation);
    }

    [Fact]
    public void Extract_UpcECommand_RejectsSixDigitCompressedInputAsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD123456^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("10-digit", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_NoBarcodeCommands_ReturnsEmpty()
    {
        var result = ZplBarcodeExpectationExtractor.Extract("^XA^FO10,10^FDPLAIN TEXT^FS^XZ");

        Assert.Empty(result);
    }
}    [InlineData(33, "C0", "А")]
    [InlineData(34, "C1", "Α")]
    [InlineData(35, "D0", "Ğ")]
    [InlineData(36, "E0", "א")]
    public void Extract_HexadecimalFieldEncoding_Ci31AndCi33ToCi36DecodeDocumentedCodePages(
        int characterSet, string encodedByte, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI" + characterSet + "^BCN,100,Y,N,N^FH_^FDVALUE_" + encodedByte + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("VALUE" + expected, expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_Ci33UndefinedByteRemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI33^BCN,100,Y,N,N^FH_^FDVALUE_98^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("undefined or invalid byte", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_Ci28DecodesUtf8Bytes()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^CI28^XA^BCN,100,Y,N,N^FH_^FDPRICE_E2_82_AC123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal("PRICE€123", expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Theory]
    [InlineData(29, "004100420043002D003100320033", "ABC-123")]
    [InlineData(30, "4100420043002D00310032003300", "ABC-123")]
    public void Extract_HexadecimalFieldEncoding_Ci29AndCi30DecodeUtf16(
        int characterSet, string encoded, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI" + characterSet + "^BCN,100,Y,N,N^FH_^FD" + encoded
            .Chunk(2).Select(pair => "_" + new string(pair)).Aggregate(string.Empty, (left, right) => left + right)
            + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal(expected, expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Theory]
    [InlineData(29, "004100")]
    [InlineData(29, "D800")]
    [InlineData(30, "410000D8")]
    public void Extract_HexadecimalFieldEncoding_InvalidUtf16RemainsInconclusive(
        int characterSet, string encoded)
    {
        var field = string.Concat(encoded.Chunk(2).Select(pair => "_" + new string(pair)));
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI" + characterSet + "^BCN,100,Y,N,N^FH_^FD" + field + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("UTF-16", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_InvalidCi28Utf8RemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI28^BCN,100,Y,N,N^FH_^FDABC_E2_82^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("invalid UTF-8", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_Ci13DecodesCodePage850()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI13^BCN,100,Y,N,N^FH_^FDCAF_82^FS^XZ");

        Assert.Equal("CAFé", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_Ci27DecodesWindows1252()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI27^BCN,100,Y,N,N^FH_^FDEUR_80^FS^XZ");

        Assert.Equal("EUR€", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_UndefinedWindows1252ByteRemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI27^BCN,100,Y,N,N^FH_^FDABC_81^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("undefined Windows-1252", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_HexadecimalFieldEncoding_UnsupportedCharacterSetRemainsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^CI31^BCN,100,Y,N,N^FH_^FDABC_E9123^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("active ^CI code page is not yet compared", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_FieldWithoutHexIndicator_DoesNotDecodeUnderscoreText()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N^FDABC_2D123^FS^XZ");

        Assert.Equal("ABC_2D123", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_VariableFieldData_ReportsLimitation()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^BCN,100,Y,N,N^FVORDER^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("^FV", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_BarcodeWithoutData_ReportsLimitation()
    {
        var result = ZplBarcodeExpectationExtractor.Extract("^XA^BCN,100,Y,N,N^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.NotNull(expectation.Limitation);
    }

    [Fact]
    public void Extract_MultipleLabels_SelectsOnlyRequestedLabel()
    {
        const string zpl = "^XA^BCN,100,Y,N,N^FDLABEL_ONE^FS^XZ^XA^BQN,2,5^FDLA,LABEL_TWO^FS^XZ";

        var first = ZplBarcodeExpectationExtractor.Extract(zpl, 0);
        var second = ZplBarcodeExpectationExtractor.Extract(zpl, 1);

        Assert.Equal("LABEL_ONE", Assert.Single(first).Value);
        Assert.Equal("LABEL_TWO", Assert.Single(second).Value);
        Assert.Empty(ZplBarcodeExpectationExtractor.Extract(zpl, 2));
    }

    [Fact]
    public void Extract_CustomCommandPrefixDeclaredBeforeLabel_ExtractsBarcodeValue()
    {
        const string zpl = "^CC! !XA!FO20,20!BCN,100,Y,N,N!FDABC123!FS!XZ";

        var result = ZplBarcodeExpectationExtractor.Extract(zpl);

        Assert.Equal("ABC123", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_NegativeLabelIndex_RejectsRequest()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ZplBarcodeExpectationExtractor.Extract("^XA^XZ", -1));
    }

    [Fact]
    public void Extract_UnsupportedBarcodeCommand_ReportsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B1N,100,Y,N^FD123456^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("not yet compared", expectation.Limitation ?? string.Empty);
    }

    [Theory]
    [InlineData("1200000123", "01212309")]
    [InlineData("1230000045", "01234531")]
    [InlineData("1234000006", "01234640")]
    [InlineData("1234500008", "01234589")]
    public void Extract_UpcECommand_CompressesValidFullUpcAData(
        string input, string expected)
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD" + input + "^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Equal(expected, expectation.Value);
        Assert.Null(expectation.Limitation);
    }

    [Fact]
    public void Extract_UpcECommand_MatchesGs1ZeroSuppressionExample()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD1234500005^FS^XZ");

        Assert.Equal("01234558", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_UpcECommand_RejectsInvalidZeroSuppressionPayloadAsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD1234500004^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.NotNull(expectation.Limitation);
    }

    [Fact]
    public void Extract_UpcECommand_RejectsSixDigitCompressedInputAsInconclusive()
    {
        var result = ZplBarcodeExpectationExtractor.Extract(
            "^XA^B9N,100,Y,N,Y^FD123456^FS^XZ");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("10-digit", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_NoBarcodeCommands_ReturnsEmpty()
    {
        var result = ZplBarcodeExpectationExtractor.Extract("^XA^FO10,10^FDPLAIN TEXT^FS^XZ");

        Assert.Empty(result);
    }
}