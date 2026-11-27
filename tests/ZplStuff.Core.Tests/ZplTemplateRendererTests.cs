using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplTemplateRendererTests
{
    [Fact]
    public void Render_ReplacesVariables_WithoutChangingOtherZpl()
    {
        const string template = "^XA^FO20,20^FD{{OrderId}}^FS^XZ";
        var values = new Dictionary<string, string?> { ["OrderId"] = "A-100" };

        var result = ZplTemplateRenderer.Render(template, values);

        Assert.Equal("^XA^FO20,20^FDA-100^FS^XZ", result.Zpl);
        Assert.Empty(result.MissingVariables);
        Assert.Empty(result.UnusedVariables);
    }

    [Fact]
    public void Render_MatchesVariableNamesWithoutCaseSensitivity()
    {
        var result = ZplTemplateRenderer.Render("{{customer.name}}", new Dictionary<string, string?>
        {
            ["Customer.Name"] = "Ada"
        });

        Assert.Equal("Ada", result.Zpl);
    }

    [Fact]
    public void Render_LeavesMissingPlaceholdersAndReportsThemOnce()
    {
        var result = ZplTemplateRenderer.Render("{{Sku}} {{Sku}} {{Lot}}", new Dictionary<string, string?>());

        Assert.Equal("{{Sku}} {{Sku}} {{Lot}}", result.Zpl);
        Assert.Equal(new[] { "Lot", "Sku" }, result.MissingVariables);
    }

    [Fact]
    public void Render_ReportsUnusedVariables()
    {
        var result = ZplTemplateRenderer.Render("{{Name}}", new Dictionary<string, string?>
        {
            ["Name"] = "Ada",
            ["Unused"] = "value"
        });

        Assert.Equal(new[] { "Unused" }, result.UnusedVariables);
    }

    [Fact]
    public void Render_NullVariableValue_IsReportedAsMissing()
    {
        var result = ZplTemplateRenderer.Render("{{Name}}", new Dictionary<string, string?>
        {
            ["Name"] = null
        });

        Assert.Equal("{{Name}}", result.Zpl);
        Assert.Equal(new[] { "Name" }, result.MissingVariables);
    }

    [Fact]
    public void Render_LeavesInvalidPlaceholderSyntaxUntouched()
    {
        const string template = "{{bad name}} {{}} {{Valid_1}}";

        var result = ZplTemplateRenderer.Render(template, new Dictionary<string, string?>
        {
            ["Valid_1"] = "OK"
        });

        Assert.Equal("{{bad name}} {{}} OK", result.Zpl);
    }

    [Fact]
    public void Render_RejectsTemplatesOverOneMegabyte()
    {
        var template = new string('X', 1_000_001);

        Assert.Throws<ArgumentException>(() =>
            ZplTemplateRenderer.Render(template, new Dictionary<string, string?>()));
    }

    [Fact]
    public void Render_RejectsMoreThanFiveHundredVariables()
    {
        var values = Enumerable.Range(0, 501)
            .ToDictionary(index => $"Value{index}", _ => (string?)"x");

        Assert.Throws<ArgumentException>(() => ZplTemplateRenderer.Render("ZPL", values));
    }
}
