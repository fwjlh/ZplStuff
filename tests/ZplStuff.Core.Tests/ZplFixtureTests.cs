using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplFixtureTests
{
    [Theory]
    [InlineData("basic-text.zpl", 6)]
    [InlineData("custom-command-prefix.zpl", 6)]
    [InlineData("graphic-field.zpl", 4)]
    [InlineData("barcode-code128.zpl", 6)]
    [InlineData("qr-code.zpl", 6)]
    [InlineData("graphic-box.zpl", 5)]
    [InlineData("multiple-labels.zpl", 10)]
    [InlineData("warehouse-shipping-label.zpl", 20)]
    [InlineData("printer-command-mix.zpl", 23)]
    public void Inspect_RepresentativeFixture_HasExpectedCommandsAndValidStructure(string fixtureName, int expectedCommandCount)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
        Assert.True(File.Exists(path), $"Fixture was not copied to test output: {path}");

        var source = File.ReadAllText(path);
        var result = ZplInspector.Inspect(source);

        Assert.Equal(expectedCommandCount, result.CommandCount);
        Assert.True(result.HasFormatStart);
        Assert.True(result.HasFormatEnd);
        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Inspect_MalformedFixture_ReportsFieldOriginDiagnostic()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "invalid-field-origin.zpl");
        var result = ZplInspector.Inspect(File.ReadAllText(path));

        var diagnostic = Assert.Single(result.Diagnostics, item => item.Code == "ZPL006");
        Assert.Equal((3, 1, 4), (diagnostic.Offset, diagnostic.Line, diagnostic.Column));
    }

    [Fact]
    public void Tokenize_FixtureCorpus_PreservesExpectedCommandSequences()
    {
        AssertCommandSequence("basic-text.zpl", ["XA", "FO", "A0", "FD", "FS", "XZ"]);
        AssertCommandSequence("custom-command-prefix.zpl", ["XA", "CC", "FO", "FD", "FS", "XZ"]);
        AssertCommandSequence("graphic-field.zpl", ["XA", "GF", "FS", "XZ"]);
        AssertCommandSequence("barcode-code128.zpl", ["XA", "FO", "BC", "FD", "FS", "XZ"]);
        AssertCommandSequence("qr-code.zpl", ["XA", "FO", "BQ", "FD", "FS", "XZ"]);
        AssertCommandSequence("graphic-box.zpl", ["XA", "FO", "GB", "FS", "XZ"]);
        AssertCommandSequence("multiple-labels.zpl", ["XA", "FO", "FD", "FS", "XZ", "XA", "FO", "FD", "FS", "XZ"]);
        AssertCommandSequence("warehouse-shipping-label.zpl", ["XA", "CI", "PW", "LL", "LH", "FO", "A0", "FD", "FS", "FO", "BY", "BC", "FD", "FS", "FO", "A0", "FD", "FS", "PQ", "XZ"]);
        AssertCommandSequence("printer-command-mix.zpl", ["XA", "PW", "LL", "LS", "FO", "GB", "FS", "FX", "FS", "FO", "A0", "FD", "FS", "FO", "BQ", "FD", "FS", "FO", "A0", "FD", "FS", "PQ", "XZ"]);
    }

    private static void AssertCommandSequence(string fixtureName, string[] expected)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
        var result = ZplCommandTokenizer.Tokenize(File.ReadAllText(path));

        Assert.Equal(expected, result.Commands.Select(command => command.Code));
        Assert.Empty(result.Diagnostics);
    }
}
