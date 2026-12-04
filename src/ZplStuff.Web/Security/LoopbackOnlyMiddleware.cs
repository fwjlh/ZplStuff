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
            || !IsAllowedBrowserOrigin(context.Request.Headers, context.Request)
            || !IsAllowedFetchSite(context.Request.Headers))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await next(context);
    }

    private static bool IsAllowedBrowserOrigin(IHeaderDictionary headers, HttpRequest request)
    {
        if (!headers.TryGetValue("Origin", out var origins))
            return IsSafeMethod(request.Method);
        if (origins.Count != 1 || string.IsNullOrWhiteSpace(origins[0]))
            return false;

        var origin = origins[0]!;
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var parsed)
            || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            || parsed.UserInfo.Length > 0
            || parsed.Query.Length > 0
            || parsed.Fragment.Length > 0
            || !origin.Equals(parsed.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase)
            || !IsLoopbackHost(parsed.Host))
            return false;

        var requestScheme = request.IsHttps ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
        var requestPort = request.Host.Port ?? (request.IsHttps ? 443 : 80);
        return string.Equals(parsed.Scheme, requestScheme, StringComparison.OrdinalIgnoreCase)
            && string.Equals(parsed.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase)
            && parsed.Port == requestPort;
    }

    private static bool IsSafeMethod(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

    private static bool IsAllowedFetchSite(IHeaderDictionary headers)
    {
        if (!headers.TryGetValue("Sec-Fetch-Site", out var fetchSites))
            return true;
        if (fetchSites.Count != 1)
            return false;

        return string.Equals(fetchSites[0], "same-origin", StringComparison.OrdinalIgnoreCase)
            || string.Equals(fetchSites[0], "none", StringComparison.OrdinalIgnoreCase);
    }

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
