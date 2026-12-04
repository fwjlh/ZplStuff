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
    public void Tokenize_GraphicFieldData_DoesNotInterpretBinaryLikePayload()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^GFA,10,10,1,^FO10,10^FS^XZ");

        Assert.Equal(["XA", "GF", "FS", "XZ"], result.Commands.Select(command => command.Code));
        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [InlineData("B", "^FS~DG,B")]
    [InlineData("C", "^FS~DG,C")]
    public void Tokenize_BinaryGraphicField_UsesDeclaredByteCountInsteadOfSearchingForFs(
        string compression, string binaryPayload)
    {
        var source = "^XA^GF" + compression + "," + binaryPayload.Length + "," +
            binaryPayload.Length + ",1," + binaryPayload + "^FS^XZ";

        var result = ZplCommandTokenizer.Tokenize(source);

        Assert.Equal(["XA", "GF", "FS", "XZ"], result.Commands.Select(command => command.Code));
        Assert.Equal(source.IndexOf(binaryPayload, StringComparison.Ordinal) + binaryPayload.Length,
            result.Commands[2].Offset);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_BinaryGraphicField_WithCustomPrefix_SkipsPayloadByByteCount()
    {
        const string payload = "!XZ!DG";
        var source = "^CC!!XA!GFB," + payload.Length + "," + payload.Length + ",1," +
            payload + "!FS!XZ";

        var result = ZplCommandTokenizer.Tokenize(source);

        Assert.Equal(["CC", "XA", "GF", "FS", "XZ"], result.Commands.Select(command => command.Code));
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_BinaryGraphicField_WithIncompleteHeader_ReportsUnsafeSource()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^GFB,5");

        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == "ZPL006" && diagnostic.Message.Contains("incomplete header", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("^XA^GFB")]
    [InlineData("^XA^GFB5,5,1,payload^FS^XZ")]
    [InlineData("^XA^GFCpayload^FS^XZ")]
    public void Tokenize_BinaryGraphicField_WithMalformedCompressionHeader_FailsClosed(string source)
    {
        var result = ZplCommandTokenizer.Tokenize(source);

        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == "ZPL006" &&
            diagnostic.Message.Contains("compression header", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Commands, command => command.Code == "FS" || command.Code == "XZ");
    }

    [Fact]
    public void Tokenize_BinaryGraphicField_ReportsTruncatedPayload()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^GFB,12,12,1,short^FS^XZ");

        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == "ZPL006" && diagnostic.Message.Contains("shorter", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Commands, command => command.Code == "FS");
    }

    [Fact]
    public void Tokenize_AsciiGraphicField_StillUsesFieldTerminator()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^GFA,10,10,1,00112233^FS^XZ");

        Assert.Equal(["XA", "GF", "FS", "XZ"], result.Commands.Select(command => command.Code));
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_CustomCommandPrefix_IsUsedAfterCc()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^CC! !FO10,10 !FDdata !FS !XZ");

        Assert.Equal(["XA", "CC", "FO", "FD", "FS", "XZ"], result.Commands.Select(command => command.Code));
        Assert.All(result.Commands.Skip(2), command => Assert.Equal('!', command.Introducer));
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_ControlPrefixCc_DoesNotChangeCommandPrefix()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA~CC!^FO10,10^FS^XZ");

        Assert.Equal(["XA", "CC", "FO", "FS", "XZ"], result.Commands.Select(command => command.Code));
        Assert.Equal('~', result.Commands[1].Introducer);
        Assert.Equal('^', result.Commands[2].Introducer);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_CommandPrefixCt_DoesNotChangeControlPrefix()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^CT#~HS^XZ");

        Assert.Equal(["XA", "CT", "HS", "XZ"], result.Commands.Select(command => command.Code));
        Assert.Equal('~', result.Commands[2].Introducer);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_CustomControlPrefix_IsUsedAfterCt()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA^CT# #DG");

        Assert.Equal(["XA", "CT", "DG"], result.Commands.Select(command => command.Code));
        Assert.Equal('#', result.Commands[2].Introducer);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_UnterminatedFieldData_ReportsFieldStartPosition()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA\n^FDmissing terminator ^FO10,10");

        Assert.Equal(["XA", "FD"], result.Commands.Select(command => command.Code));
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("ZPL002", diagnostic.Code);
        Assert.Equal(ZplDiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal((4, 2, 1), (diagnostic.Offset, diagnostic.Line, diagnostic.Column));
        Assert.Contains("expected ^FS", diagnostic.Message);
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
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("ZPL001", diagnostic.Code);
        Assert.Equal((0, 1, 1), (diagnostic.Offset, diagnostic.Line, diagnostic.Column));
        Assert.Equal(ZplDiagnosticSeverity.Error, diagnostic.Severity);
    }

    [Fact]
    public void Tokenize_CrlfAndSupplementaryCharacters_UsesUtf16OffsetsAndLineColumns()
    {
        var result = ZplCommandTokenizer.Tokenize("^XA\r\n^FD😀^FS^XZ");

        var fieldData = result.Commands.Single(command => command.Code == "FD");
        var fieldTerminator = result.Commands.Single(command => command.Code == "FS");
        var formatEnd = result.Commands.Single(command => command.Code == "XZ");

        Assert.Equal((5, 2, 1), (fieldData.Offset, fieldData.Line, fieldData.Column));
        Assert.Equal((10, 2, 6), (fieldTerminator.Offset, fieldTerminator.Line, fieldTerminator.Column));
        Assert.Equal((13, 2, 9), (formatEnd.Offset, formatEnd.Line, formatEnd.Column));
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Tokenize_SourceAboveOneMegabyte_ReturnsBoundedDiagnostic()
    {
        var result = ZplCommandTokenizer.Tokenize(new string('X', 1_000_001));

        Assert.Empty(result.Commands);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("ZPL000", diagnostic.Code);
        Assert.Equal(ZplDiagnosticSeverity.Error, diagnostic.Severity);
    }

    [Fact]
    public void Tokenize_MoreThanFiftyThousandCommands_StopsAtTheLimit()
    {
        var result = ZplCommandTokenizer.Tokenize(string.Concat(Enumerable.Repeat("^FO", 50_001)));

        Assert.Equal(50_000, result.Commands.Count);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "ZPL007");
    }

    [Fact]
    public void Tokenize_ManyInvalidIntroducers_CapsDiagnosticsAndReportsSuppression()
    {
        var source = string.Concat(Enumerable.Repeat("^?", 3_000));

        var result = ZplCommandTokenizer.Tokenize(source);

        Assert.Equal(2_000, result.Diagnostics.Count);
        Assert.Equal("ZPL008", result.Diagnostics[^1].Code);
        Assert.Contains("suppressed", result.Diagnostics[^1].Message);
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

    [Fact]
    public void Tokenize_PreCancelledRequest_StopsBeforeWork()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => ZplCommandTokenizer.Tokenize("^XA^XZ", cancellation.Token));
    }

}
