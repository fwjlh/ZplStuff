using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplParameterAnalyzerTests
{
    [Theory]
    [InlineData("^XA^FO^FDText^FS^XZ")]
    [InlineData("^XA^FO10^FDText^FS^XZ")]
    [InlineData("^XA^FO,20^FDText^FS^XZ")]
    [InlineData("^XA^FO10,^FDText^FS^XZ")]
    [InlineData("^XA^FO10,20^FDText^FS^XZ")]
    [InlineData("^XA^FO10,20,0^FDText^FS^XZ")]
    [InlineData("^XA^FO10,20,1^FDText^FS^XZ")]
    [InlineData("^XA^FO10,20,2^FDText^FS^XZ")]
    public void Inspect_ValidFieldOrigin_DoesNotReportParameterDiagnostic(string source)
    {
        var result = ZplInspector.Inspect(source);

        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == "ZPL006");
    }

    [Theory]
    [InlineData("^XA^FOx,20^FDText^FS^XZ")]
    [InlineData("^XA^FO-1,20^FDText^FS^XZ")]
    [InlineData("^XA^FO32001,20^FDText^FS^XZ")]
    [InlineData("^XA^FO10,20,3^FDText^FS^XZ")]
    [InlineData("^XA^FO10,20,1,4^FDText^FS^XZ")]
    public void Inspect_InvalidFieldOrigin_ReportsStructuredDiagnostic(string source)
    {
        var result = ZplInspector.Inspect(source);

        var diagnostic = Assert.Single(result.Diagnostics.Where(item => item.Code == "ZPL006"));
        Assert.Equal(3, diagnostic.Offset);
        Assert.Equal((1, 4), (diagnostic.Line, diagnostic.Column));
        Assert.Equal(ZplDiagnosticSeverity.Error, diagnostic.Severity);
    }

    [Fact]
    public void Inspect_InvalidFieldOrigin_AfterNewline_ReportsExactSourceLocation()
    {
        var result = ZplInspector.Inspect("^XA\n^FOx,20^FDText^FS^XZ");

        var diagnostic = Assert.Single(result.Diagnostics.Where(item => item.Code == "ZPL006"));
        Assert.Equal((4, 2, 1), (diagnostic.Offset, diagnostic.Line, diagnostic.Column));
    }

    [Fact]
    public void Inspect_CommandLookingTextInsideFieldData_IsNotValidatedAsACommand()
    {
        var result = ZplInspector.Inspect("^XA^FO10,20^FDliteral ^FObad,20^FS^XZ");

        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == "ZPL006");
    }

    [Fact]
    public void Inspect_CustomCommandPrefix_ValidatesFieldOriginParameters()
    {
        var result = ZplInspector.Inspect("^CC!!XA!FO10,20!FDText!FS!XZ");

        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == "ZPL006");
    }

    [Fact]
    public void Inspect_ManyInvalidFieldOrigins_CapsDiagnosticsAndReportsSuppression()
    {
        var source = string.Concat(Enumerable.Repeat("^FO-1,-1", 3_000));
        var commands = ZplCommandTokenizer.Tokenize(source).Commands;

        var diagnostics = ZplParameterAnalyzer.Analyze(source, commands);

        Assert.Equal(2_000, diagnostics.Count);
        Assert.Equal("ZPL008", diagnostics[^1].Code);
    }

    [Fact]
    public void Inspect_InvalidFieldOrigin_DoesNotHideStructureDiagnostics()
    {
        var result = ZplInspector.Inspect("^XA^FObad,20");

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "ZPL005");
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "ZPL006");
    }

    [Fact]
    public void Analyze_PreCancelledRequest_StopsBeforeWork()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => ZplParameterAnalyzer.Analyze("^XA", [], cancellation.Token));
    }

}
