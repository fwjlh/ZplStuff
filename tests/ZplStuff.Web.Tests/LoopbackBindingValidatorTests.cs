using Microsoft.Extensions.Configuration;
using ZplStuff.Web.Security;
using Xunit;

namespace ZplStuff.Web.Tests;

public sealed class LoopbackBindingValidatorTests
{
    [Fact]
    public void Validate_NoExplicitUrl_AllowsKestrelDefault()
    {
        var configuration = BuildConfiguration([]);

        LoopbackBindingValidator.Validate(configuration);
    }

    [Theory]
    [InlineData("http://localhost:5055")]
    [InlineData("https://localhost:5056")]
    [InlineData("http://127.0.0.1:5055")]
    [InlineData("http://[::1]:5055")]
    public void Validate_LoopbackUrl_AllowsBinding(string url)
    {
        var configuration = BuildConfiguration([new KeyValuePair<string, string?>("urls", url)]);

        LoopbackBindingValidator.Validate(configuration);
    }

    [Theory]
    [InlineData("http://0.0.0.0:5055")]
    [InlineData("http://*:5055")]
    [InlineData("http://+:5055")]
    [InlineData("http://192.0.2.10:5055")]
    [InlineData("http://localhost.attacker.example:5055")]
    [InlineData("http://localhost.:5055")]
    [InlineData("ftp://localhost:5055")]
    [InlineData("http://user@localhost:5055")]
    [InlineData("http://localhost:5055/path")]
    [InlineData("http://localhost:5055?forward=1")]
    [InlineData("http://localhost:5055#fragment")]
    [InlineData("http://localhost:5055;")]
    public void Validate_NonLoopbackOrAmbiguousUrl_RejectsStartup(string url)
    {
        var configuration = BuildConfiguration([new KeyValuePair<string, string?>("urls", url)]);

        Assert.Throws<InvalidOperationException>(() => LoopbackBindingValidator.Validate(configuration));
    }


    [Theory]
    [InlineData("http_ports", "5055")]
    [InlineData("https_ports", "5056")]
    public void Validate_PortOnlyBindingSettings_RejectStartup(string key, string value)
    {
        var configuration = BuildConfiguration([new KeyValuePair<string, string?>(key, value)]);

        Assert.Throws<InvalidOperationException>(() => LoopbackBindingValidator.Validate(configuration));
    }

    [Fact]
    public void Validate_KestrelEndpoint_RejectsWildcardBinding()
    {
        var configuration = BuildConfiguration([
            new KeyValuePair<string, string?>("Kestrel:Endpoints:Public:Url", "http://0.0.0.0:5055")
        ]);

        Assert.Throws<InvalidOperationException>(() => LoopbackBindingValidator.Validate(configuration));
    }

    [Fact]
    public void Validate_KestrelEndpoint_AllowsLoopbackBinding()
    {
        var configuration = BuildConfiguration([
            new KeyValuePair<string, string?>("Kestrel:Endpoints:Local:Url", "http://localhost:5055")
        ]);

        LoopbackBindingValidator.Validate(configuration);
    }

    [Fact]
    public void Validate_KestrelEndpoint_WithoutUrl_RejectsStartup()
    {
        var configuration = BuildConfiguration([
            new KeyValuePair<string, string?>("Kestrel:Endpoints:Public:Port", "5055")
        ]);

        Assert.Throws<InvalidOperationException>(() => LoopbackBindingValidator.Validate(configuration));
    }

    private static IConfiguration BuildConfiguration(IEnumerable<KeyValuePair<string, string?>> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
