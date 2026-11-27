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
            || !IsLoopbackClient(context.Connection.RemoteIpAddress))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await next(context);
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
