using System.Net;
using Microsoft.AspNetCore.Http;

namespace ZplStuff.Web.Security;

public sealed class LoopbackOnlyMiddleware(RequestDelegate next)
{
    private static readonly HashSet<string> AllowedHostNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "localhost"
    };

    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsLoopbackHost(context.Request.Host.Host)
            || !IsLoopbackClient(context.Connection.RemoteIpAddress)
            || !IsAllowedBrowserOrigin(context.Request.Headers["Origin"].ToString(), context.Request)
            || IsCrossSiteFetch(context.Request.Headers))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await next(context);
    }

    private static bool IsAllowedBrowserOrigin(string origin, HttpRequest request)
    {
        if (string.IsNullOrWhiteSpace(origin))
            return true;

        if (!Uri.TryCreate(origin, UriKind.Absolute, out var parsed)
            || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            || !IsLoopbackHost(parsed.Host))
            return false;

        var requestScheme = request.IsHttps ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
        var requestPort = request.Host.Port ?? (request.IsHttps ? 443 : 80);
        return string.Equals(parsed.Scheme, requestScheme, StringComparison.OrdinalIgnoreCase)
            && string.Equals(parsed.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase)
            && parsed.Port == requestPort;
    }

    private static bool IsCrossSiteFetch(IHeaderDictionary headers) =>
        headers.TryGetValue("Sec-Fetch-Site", out var fetchSite)
        && fetchSite.Count > 0
        && !string.Equals(fetchSite[0], "same-origin", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(fetchSite[0], "none", StringComparison.OrdinalIgnoreCase);

    private static bool IsLoopbackHost(string host)
    {
        var normalizedHost = host.Trim('[', ']');
        return AllowedHostNames.Contains(normalizedHost)
            || IPAddress.TryParse(normalizedHost, out var address) && IsLoopbackAddress(address);
    }

    private static bool IsLoopbackClient(IPAddress? address) =>
        address is not null && IsLoopbackAddress(address);

    private static bool IsLoopbackAddress(IPAddress address)
    {
        var normalizedAddress = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return IPAddress.IsLoopback(normalizedAddress);
    }
}
