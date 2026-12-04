using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplTemplateBatchRendererTests
{
    [Fact]
    public void Render_MultipleRows_ProducesOneLabelPerRow()
    {
        var rows = new IReadOnlyDictionary<string, string?>[]
        {
            new Dictionary<string, string?> { ["Id"] = "100" },
            new Dictionary<string, string?> { ["Id"] = "200" }
        };

        var result = ZplTemplateBatchRenderer.Render("^XA^FD{{Id}}^FS^XZ", rows);

        Assert.Equal(2, result.RowCount);
        Assert.Equal("^XA^FD100^FS^XZ" + Environment.NewLine + "^XA^FD200^FS^XZ", result.Zpl);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Render_MissingValues_ReportsTheAffectedRow()
    {
        var rows = new IReadOnlyDictionary<string, string?>[]
        {
            new Dictionary<string, string?> { ["Id"] = "100" },
            new Dictionary<string, string?>()
        };

        var result = ZplTemplateBatchRenderer.Render("^XA^FD{{Id}}^FS^XZ", rows);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(2, diagnostic.RowNumber);
        Assert.Equal(new[] { "Id" }, diagnostic.MissingVariables);
    }

    [Fact]
    public void Render_EmptyRows_RejectsBatch()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            ZplTemplateBatchRenderer.Render("^XA^XZ", []));

        Assert.Contains("at least one data row", exception.Message);
    }

    [Fact]
    public void Render_NullRow_IdentifiesTheInvalidRow()
    {
        var rows = new IReadOnlyDictionary<string, string?>[]
        {
            new Dictionary<string, string?> { ["Id"] = "100" },
            null!
        };

        var exception = Assert.Throws<ArgumentException>(() =>
            ZplTemplateBatchRenderer.Render("^XA^FD{{Id}}^FS^XZ", rows));

        Assert.Contains("row 2 is null", exception.Message);
    }

    [Fact]
    public void Render_MoreThanFiveHundredRows_RejectsBatch()
    {
        var rows = Enumerable.Range(0, 501)
            .Select(_ => (IReadOnlyDictionary<string, string?>)new Dictionary<string, string?>())
            .ToArray();

        Assert.Throws<ArgumentException>(() => ZplTemplateBatchRenderer.Render("^XA^XZ", rows));
    }

    [Fact]
    public void Render_OutputAboveFiveMegabytes_RejectsBatch()
    {
        const string template = "^XA^FD{{Value}}^FS^XZ";
        var row = new Dictionary<string, string?> { ["Value"] = new string('X', 999_990) };
        var rows = Enumerable.Repeat((IReadOnlyDictionary<string, string?>)row, 6).ToArray();

        Assert.Throws<ArgumentException>(() => ZplTemplateBatchRenderer.Render(template, rows));
    }
    [Fact]
    public void Render_PreCancelledRequest_StopsBeforeBatchValidation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() =>
            ZplTemplateBatchRenderer.Render(
                "^XA^XZ",
                new IReadOnlyDictionary<string, string?>[] { new Dictionary<string, string?>() },
                cancellation.Token));
    }

}
