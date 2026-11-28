using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplBarcodeExpectationEncodingTests
{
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
}
