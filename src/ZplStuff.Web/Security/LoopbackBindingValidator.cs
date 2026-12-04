using System.Net;
using Microsoft.Extensions.Configuration;

namespace ZplStuff.Web.Security;

public static class LoopbackBindingValidator
{
    public static void Validate(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ValidateConfiguredUrls(configuration["urls"]);
        ValidatePortOnlyBindings(configuration["http_ports"], configuration["https_ports"]);
        ValidateKestrelEndpoints(configuration.GetSection("Kestrel:Endpoints"));
    }

    private static void ValidateConfiguredUrls(string? configuredUrls)
    {
        if (string.IsNullOrWhiteSpace(configuredUrls))
            return;

        var urls = configuredUrls.Split(';', StringSplitOptions.None);
        foreach (var url in urls)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException("ZplStuff only supports loopback listening addresses.");
            ValidateUrl(url.Trim());
        }
    }

    private static void ValidatePortOnlyBindings(string? httpPorts, string? httpsPorts)
    {
        if (!string.IsNullOrWhiteSpace(httpPorts) || !string.IsNullOrWhiteSpace(httpsPorts))
            throw new InvalidOperationException(
                "ZplStuff rejects HTTP_PORTS/HTTPS_PORTS because port-only settings bind beyond the loopback interface.");
    }

    private static void ValidateKestrelEndpoints(IConfigurationSection endpoints)
    {
        foreach (var endpoint in endpoints.GetChildren())
        {
            var url = endpoint["Url"];
            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException("Every configured Kestrel endpoint must declare an explicit loopback URL.");
            ValidateUrl(url.Trim());
        }
    }

    private static void ValidateUrl(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")
            || uri.UserInfo.Length > 0
            || uri.Query.Length > 0
            || uri.Fragment.Length > 0
            || uri.AbsolutePath != "/"
            || !IsLoopbackHost(uri.Host))
            throw new InvalidOperationException(
                "ZplStuff is localhost-only. Configure only http://localhost, https://localhost, or a loopback IP address.");
    }

    private static bool IsLoopbackHost(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || IPAddress.TryParse(host.Trim('[', ']'), out var address) && IPAddress.IsLoopback(address);
}
