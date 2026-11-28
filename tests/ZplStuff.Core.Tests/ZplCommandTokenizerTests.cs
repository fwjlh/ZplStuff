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

    [Fact]
    public void Tokenize_FieldData_DoesNotInterpretCommandLookingText()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^FDCaret ^FO10,20 and ~DG and ^XA^FS^XZ");

        Assert.Equal(["XA", "FD", "FS", "XZ"], result.Commands.Select(command => command.Code));
        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [InlineData("^FVvalue ^FO10,10^FS")]
    [InlineData("^FXcomment ^XA and ~DG^FS")]
    public void Tokenize_FieldVariablesAndComments_SkipPayloadCommands(string source)
    {
        var result = ZplCommandTokenizer.Tokenize(source);

        Assert.DoesNotContain(result.Commands, command => command.Code == "FO" || command.Code == "XA" || command.Code == "DG");
        Assert.Contains(result.Commands, command => command.Code == "FS");
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_UnterminatedFieldData_ReportsFieldStartPosition()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA\n^FDmissing terminator ^FO10,10");

        Assert.Equal(["XA", "FD"], result.Commands.Select(command => command.Code));
        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Contains("line 2, column 1") && diagnostic.Contains("expected ^FS"));
    }

    [Fact]
    public void Tokenize_FieldTerminator_HasCorrectPositionAfterMultilinePayload()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^FDfirst\nsecond^FS");

        var terminator = Assert.Single(result.Commands.Where(command => command.Code == "FS"));
        Assert.Equal((2, 7), (terminator.Line, terminator.Column));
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
