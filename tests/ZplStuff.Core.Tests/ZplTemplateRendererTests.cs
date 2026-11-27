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

    [Theory]
    [InlineData("^FS^XZ")]
    [InlineData("~JA")]
    [InlineData("safe text ^XA unsafe")]
    public void Render_RejectsZplCommandIntroducersInVariableValues(string value)
    {
        var values = new Dictionary<string, string?> { ["Name"] = value };

        var exception = Assert.Throws<ArgumentException>(() =>
            ZplTemplateRenderer.Render("^XA^FD{{Name}}^FS^XZ", values));

        Assert.Contains("command introducers", exception.Message);
    }

    [Fact]
    public void Render_AllowsOrdinarySpecialCharactersInVariableValues()
    {
        const string value = "Order #100 / A&B (fragile) - 50%";
        var result = ZplTemplateRenderer.Render(
            "^XA^FD{{Name}}^FS^XZ",
            new Dictionary<string, string?> { ["Name"] = value });

        Assert.Equal("^XA^FD" + value + "^FS^XZ", result.Zpl);
    }

    [Fact]
    public void Render_RejectsInvalidVariableIdentifiers()
    {
        var values = new Dictionary<string, string?> { ["bad name"] = "value" };

        Assert.Throws<ArgumentException>(() => ZplTemplateRenderer.Render("{{Name}}", values));
    }

    [Fact]
    public void Render_RejectsDuplicateVariableNamesIgnoringCase()
    {
        var values = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Name"] = "first",
            ["name"] = "second"
        };

        Assert.Throws<ArgumentException>(() => ZplTemplateRenderer.Render("{{Name}}", values));
    }

    [Fact]
    public void Render_RejectsVariableDataAboveOneMegabyte()
    {
        var values = new Dictionary<string, string?> { ["Value"] = new string('x', 1_000_000) };

        Assert.Throws<ArgumentException>(() => ZplTemplateRenderer.Render("{{Value}}", values));
    }

    [Fact]
    public void Render_RejectsSubstitutedOutputAboveFiveMegabytes()
    {
        var template = string.Concat(Enumerable.Repeat("{{Value}}", 6));
        var values = new Dictionary<string, string?> { ["Value"] = new string('x', 900_000) };

        Assert.Throws<ArgumentException>(() => ZplTemplateRenderer.Render(template, values));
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
