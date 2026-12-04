using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplTemplateValidatorTests
{
    [Fact]
    public void Validate_ReportsMalformedFormattingRuleWithExactPosition()
    {
        const string template = "^XA\n^FD{{Name|currency}} {{OrderId}}^FS^XZ";
        var result = ZplTemplateValidator.Validate(template, new Dictionary<string, string?>
        {
            ["OrderId"] = "100042",
            ["Unused"] = "value"
        });

        var issue = Assert.Single(result.FormatDiagnostics);
        Assert.Equal("TPL001", issue.Code);
        Assert.Equal((7, 2, 4), (issue.Offset, issue.Line, issue.Column));
        Assert.Contains("currency", issue.Message);
        Assert.Empty(result.ZplDiagnostics);
        Assert.Empty(result.MissingVariables);
        Assert.Equal(new[] { "Unused" }, result.UnusedVariables);
    }

    [Fact]
    public void Validate_ReportsMissingAndUnusedVariables()
    {
        var result = ZplTemplateValidator.Validate(
            "^XA^FD{{OrderId}} {{Customer}}^FS^XZ",
            new Dictionary<string, string?> { ["OrderId"] = "100042", ["Unused"] = "value" });

        Assert.Equal(new[] { "Customer" }, result.MissingVariables);
        Assert.Equal(new[] { "Unused" }, result.UnusedVariables);
        Assert.Empty(result.FormatDiagnostics);
        Assert.Empty(result.DataDiagnostics);
    }

    [Fact]
    public void Validate_ReportsZplDiagnosticsAndWarnings()
    {
        var result = ZplTemplateValidator.Validate("^XA^FDunfinished", new Dictionary<string, string?>());

        Assert.Contains(result.ZplDiagnostics, item => item.Code == "ZPL002");
        Assert.Contains(result.ZplDiagnostics, item => item.Code == "ZPL005");
        Assert.NotEmpty(result.ZplWarnings);
    }

    [Fact]
    public void Validate_ReportsTypedValueErrors()
    {
        var result = ZplTemplateValidator.Validate(
            "^XA^FD{{Total|number:N2}}^FS^XZ",
            new Dictionary<string, string?> { ["Total"] = "not-a-number" });

        var diagnostic = Assert.Single(result.DataDiagnostics);
        Assert.Contains("Total", diagnostic);
        Assert.Empty(result.MissingVariables);
    }

    [Fact]
    public void Validate_RejectsOverlongTemplateBeforeAnalysis()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            ZplTemplateValidator.Validate(new string('x', 1_000_001), new Dictionary<string, string?>()));

        Assert.Contains("1 MB", exception.Message);
    }

    [Fact]
    public void Validate_RejectsMoreThanFiveHundredSampleValues()
    {
        var values = Enumerable.Range(0, 501)
            .ToDictionary(index => "Value" + index, _ => (string?)"x");

        var exception = Assert.Throws<ArgumentException>(() =>
            ZplTemplateValidator.Validate("ZPL", values));

        Assert.Contains("500", exception.Message);
    }

    [Fact]
    public void Validate_RejectsSampleDataAboveAggregateLimitBeforeAnalysis()
    {
        var values = new Dictionary<string, string?>
        {
            ["First"] = new string('a', 600_000),
            ["Second"] = new string('b', 400_001)
        };

        var exception = Assert.Throws<ArgumentException>(() =>
            ZplTemplateValidator.Validate("{{First}}", values));

        Assert.Contains("1 MB", exception.Message);
    }

    [Fact]
    public void Validate_RejectsSampleNamesThatDifferOnlyByCase()
    {
        var values = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Name"] = "First",
            ["name"] = "Second"
        };

        var exception = Assert.Throws<ArgumentException>(() =>
            ZplTemplateValidator.Validate("{{Name}}", values));

        Assert.Contains("unique", exception.Message);
    }

    [Fact]
    public void Validate_ReportsManyMalformedFormatsWithLinearSourcePositions()
    {
        var template = string.Join("\n", Enumerable.Repeat("{{Name|currency}}", 5_000));

        var result = ZplTemplateValidator.Validate(template, new Dictionary<string, string?>());

        Assert.Equal(2_000, result.FormatDiagnostics.Count);
        var last = result.FormatDiagnostics[^1];
        Assert.Equal("TPL999", last.Code);
        Assert.Equal(2_000, last.Line);
        Assert.Equal(1, last.Column);
    }

    [Fact]
    public void Validate_AcceptsValidFormattingRules()
    {
        var result = ZplTemplateValidator.Validate(
            "^XA^FD{{Name|upper}} {{Total|number:N2}} {{Date|date:yyyy-MM-dd}}^FS^XZ",
            new Dictionary<string, string?>
            {
                ["Name"] = "ada",
                ["Total"] = "12.5",
                ["Date"] = "2026-11-28"
            });

        Assert.Empty(result.FormatDiagnostics);
        Assert.Empty(result.DataDiagnostics);
        Assert.Empty(result.ZplDiagnostics);
        Assert.Empty(result.ZplWarnings);
    }

    [Fact]
    public void Validate_PreCancelledRequest_StopsBeforeWork()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => ZplTemplateValidator.Validate("^XA^XZ", new Dictionary<string, string?>(), cancellation.Token));
    }

}
