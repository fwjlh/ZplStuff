using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplStructureAnalyzerTests
{
    [Fact]
    public void Analyze_BalancedFormats_ReturnsNoDiagnostics()
    {
        var commands = ZplCommandTokenizer.Tokenize("^XA^FO10,10^FDOne^FS^XZ^XA^XZ").Commands;

        Assert.Empty(ZplStructureAnalyzer.Analyze(commands));
    }

    [Fact]
    public void Analyze_NestedStart_ReportsTheSecondStart()
    {
        var commands = ZplCommandTokenizer.Tokenize("^XA^XA^XZ").Commands;

        var diagnostic = Assert.Single(ZplStructureAnalyzer.Analyze(commands));

        Assert.Equal("ZPL003", diagnostic.Code);
        Assert.Equal(3, diagnostic.Offset);
        Assert.Equal(1, diagnostic.Line);
        Assert.Equal(4, diagnostic.Column);
    }

    [Fact]
    public void Analyze_UnexpectedEnd_ReportsTheEndCommand()
    {
        var commands = ZplCommandTokenizer.Tokenize("^XZ").Commands;

        var diagnostic = Assert.Single(ZplStructureAnalyzer.Analyze(commands));

        Assert.Equal("ZPL004", diagnostic.Code);
        Assert.Equal(0, diagnostic.Offset);
    }

    [Fact]
    public void Analyze_MissingEnd_ReportsTheOpeningCommand()
    {
        var commands = ZplCommandTokenizer.Tokenize("^XA^FO10,10").Commands;

        var diagnostic = Assert.Single(ZplStructureAnalyzer.Analyze(commands));

        Assert.Equal("ZPL005", diagnostic.Code);
        Assert.Equal(0, diagnostic.Offset);
    }

    [Fact]
    public void Analyze_ControlCommandsAndPayloadText_DoNotChangeFormatState()
    {
        var commands = ZplCommandTokenizer.Tokenize("^XA~HS^FD^XA^XZ^FS^XZ").Commands;

        Assert.Empty(ZplStructureAnalyzer.Analyze(commands));
    }

    [Fact]
    public void Analyze_ManyNestedStarts_CapsDiagnosticsAndReportsSuppression()
    {
        var commands = ZplCommandTokenizer.Tokenize(
            string.Concat(Enumerable.Repeat("^XA", 3_000))).Commands;

        var diagnostics = ZplStructureAnalyzer.Analyze(commands);

        Assert.Equal(2_000, diagnostics.Count);
        Assert.Equal("ZPL008", diagnostics[^1].Code);
    }

    [Fact]
    public void Analyze_NullCommands_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ZplStructureAnalyzer.Analyze(null!));
    }

    [Fact]
    public void Analyze_PreCancelledRequest_StopsBeforeWork()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => ZplStructureAnalyzer.Analyze([], cancellation.Token));
    }

}
