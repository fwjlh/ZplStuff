using Xunit;
using ZplStuff.Core;

namespace ZplStuff.Core.Tests;

public sealed class ZplTemplateVariableInspectorTests
{
    [Fact]
    public void Inspect_ReturnsUniqueVariablesAndOccurrenceCounts()
    {
        var result = ZplTemplateVariableInspector.Inspect(
            "^XA^FD{{OrderId}} {{ Customer }} {{orderid}}^FS^XZ");

        Assert.Collection(
            result,
            variable =>
            {
                Assert.Equal("OrderId", variable.Name);
                Assert.Equal(2, variable.Occurrences);
            },
            variable =>
            {
                Assert.Equal("Customer", variable.Name);
                Assert.Equal(1, variable.Occurrences);
            });
    }

    [Fact]
    public void Inspect_IsCaseInsensitiveButPreservesFirstSpelling()
    {
        var result = ZplTemplateVariableInspector.Inspect("{{Sku}} {{sku}}");

        var variable = Assert.Single(result);
        Assert.Equal("Sku", variable.Name);
        Assert.Equal(2, variable.Occurrences);
    }

    [Theory]
    [InlineData("{{bad name}}")]
    [InlineData("{{}}")]
    [InlineData("{{.bad}}")]
    public void Inspect_IgnoresInvalidPlaceholderSyntax(string template)
    {
        Assert.Empty(ZplTemplateVariableInspector.Inspect(template));
    }

    [Fact]
    public void Inspect_OverlongVariableName_IgnoresPlaceholder()
    {
        var name = "A" + new string('B', 128);

        Assert.Empty(ZplTemplateVariableInspector.Inspect("{{" + name + "}}"));
    }

    [Fact]
    public void Inspect_MoreThanFiveHundredUniqueVariables_RejectsTemplate()
    {
        var template = string.Join(
            " ",
            Enumerable.Range(0, 501).Select(index => "{{Variable" + index + "}}"));

        var exception = Assert.Throws<ArgumentException>(() =>
            ZplTemplateVariableInspector.Inspect(template));

        Assert.Contains("500 variables", exception.Message);
    }

    [Fact]
    public void Inspect_EmptyTemplate_ReturnsNoVariables()
    {
        Assert.Empty(ZplTemplateVariableInspector.Inspect(string.Empty));
    }

    [Fact]
    public void Inspect_OverlongTemplate_RejectsRequest()
    {
        Assert.Throws<ArgumentException>(() =>
            ZplTemplateVariableInspector.Inspect(new string('x', 1_000_001)));
    }
}
