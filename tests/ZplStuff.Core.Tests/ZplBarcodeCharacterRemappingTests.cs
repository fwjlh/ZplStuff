using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplBarcodeCharacterRemappingTests
{
    [Fact]
    public void Extract_CustomRemapping_TransformsPlainAsciiFieldData()
    {
        var result = Extract("^CI0,66,65", "^FDABC");

        Assert.Equal("BBC", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_CustomRemapping_TransformsLiteralAndHexadecimalBytes()
    {
        var result = Extract("^CI0,66,65^FH_", "^FDA_41");

        Assert.Equal("BB", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_CustomRemapping_AppliesEveryDeclaredPair()
    {
        var result = Extract("^CI0,66,65,90,88", "^FDAXYZ");

        Assert.Equal("BBYZZ", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_CustomRemapping_ResetsWhenNextCharacterSetCommandOmitsPairs()
    {
        var result = Extract("^CI0,66,65^CI0", "^FDA");

        Assert.Equal("A", Assert.Single(result).Value);
    }

    [Theory]
    [InlineData("^CI0,66")]
    [InlineData("^CI0,256,65")]
    [InlineData("^CI0,66,256")]
    [InlineData("^CI0,66,not-a-byte")]
    [InlineData("^CI28,66,65")]
    public void Extract_CustomRemapping_InvalidPairsRemainInconclusive(string characterSetCommand)
    {
        var result = Extract(characterSetCommand, "^FDA");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.NotNull(expectation.Limitation);
    }

    [Fact]
    public void Extract_CustomRemapping_RejectsDuplicateDestinationBytes()
    {
        var result = Extract("^CI0,66,65,67,65", "^FDA");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("duplicate destination", expectation.Limitation ?? string.Empty);
    }

    [Fact]
    public void Extract_CustomRemapping_AcceptsTheDocumented256PairLimit()
    {
        var pairs = Enumerable.Range(0, 256)
            .Select(value => (value == 65 ? 66 : value).ToString() + "," + value.ToString());
        var result = Extract("^CI0," + string.Join(",", pairs), "^FDA");

        Assert.Equal("B", Assert.Single(result).Value);
    }

    [Fact]
    public void Extract_CustomRemapping_RejectsMoreThan256Pairs()
    {
        var pairs = Enumerable.Range(0, 257).Select(value => "66," + (value % 256).ToString());
        var result = Extract("^CI0," + string.Join(",", pairs), "^FDA");

        var expectation = Assert.Single(result);
        Assert.Null(expectation.Value);
        Assert.Contains("256", expectation.Limitation ?? string.Empty);
    }

    private static IReadOnlyList<ZplBarcodeExpectation> Extract(
        string characterSetCommands,
        string fieldCommand) =>
        ZplBarcodeExpectationExtractor.Extract(
            "^XA" + characterSetCommands + "^BCN,100,Y,N,N" + fieldCommand + "^FS^XZ");
}
