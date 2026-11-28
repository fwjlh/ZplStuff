using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplCommandTokenizerTests
{
    [Fact]
    public void Tokenize_Commands_ReturnsCodesAndSourcePositions()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA\n^FO20,20~DG");

        Assert.Equal(["XA", "FO", "DG"], result.Commands.Select(command => command.Code));
        Assert.Equal((1, 1), (result.Commands[0].Line, result.Commands[0].Column));
        Assert.Equal((2, 1), (result.Commands[1].Line, result.Commands[1].Column));
        Assert.Equal('~', result.Commands[2].Introducer);
        Assert.Equal(0, result.Diagnostics.Count);
    }

    [Theory]
    [InlineData("^")]
    [InlineData("^X")]
    [InlineData("^ X")]
    [InlineData("~?A")]
    public void Tokenize_InvalidIntroducer_ReportsPosition(string source)
    {
        var result = ZplCommandTokenizer.Tokenize(source);

        Assert.Empty(result.Commands);
        Assert.Single(result.Diagnostics);
        Assert.Contains("line 1, column 1", result.Diagnostics[0]);
    }

    [Fact]
    public void Tokenize_EmptySource_ReturnsNoCommandsOrDiagnostics()
    {
        var result = ZplCommandTokenizer.Tokenize(null);

        Assert.Empty(result.Commands);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_LowercaseCommand_NormalizesCode()
    {
        var result = ZplCommandTokenizer.Tokenize("^xa");

        Assert.Equal("XA", Assert.Single(result.Commands).Code);
    }
}
