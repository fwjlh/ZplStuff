using Microsoft.AspNetCore.Http;
using ZplStuff.Web.Security;
using Xunit;

namespace ZplStuff.Web.Tests;

public sealed class ResponseSecurityHeadersMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_AddsBrowserSecurityHeaders()
    {
        var context = CreateContext("/");

        await InvokeAsync(context);

        AssertHeader(context, "X-Content-Type-Options", "nosniff");
        AssertHeader(context, "X-Frame-Options", "DENY");
        AssertHeader(context, "Referrer-Policy", "no-referrer");
        AssertHeader(context, "Cross-Origin-Opener-Policy", "same-origin");
        AssertHeader(context, "Cross-Origin-Resource-Policy", "same-origin");
        AssertHeader(context, "X-Permitted-Cross-Domain-Policies", "none");
        Assert.Contains("default-src 'self'", context.Response.Headers["Content-Security-Policy"].ToString());
        Assert.Contains("object-src 'none'", context.Response.Headers.ContentSecurityPolicy.ToString());
        Assert.Contains("frame-ancestors 'none'", context.Response.Headers.ContentSecurityPolicy.ToString());
        Assert.Contains("usb=()", context.Response.Headers["Permissions-Policy"].ToString());
    }

    [Fact]
    public async Task InvokeAsync_AddsHstsOnlyForHttps()
    {
        var secureContext = CreateContext("/");
        secureContext.Request.IsHttps = true;
        await InvokeAsync(secureContext);

        var insecureContext = CreateContext("/");
        await InvokeAsync(insecureContext);

        AssertHeader(secureContext, "Strict-Transport-Security", "max-age=31536000");
        Assert.False(insecureContext.Response.Headers.ContainsKey("Strict-Transport-Security"));
    }

    [Fact]
    public async Task InvokeAsync_DisablesCachingForApiResponses()
    {
        var context = CreateContext("/api/data/query");

        await InvokeAsync(context);

        AssertHeader(context, "Cache-Control", "no-store, max-age=0");
        AssertHeader(context, "Pragma", "no-cache");
        AssertHeader(context, "Expires", "0");
    }

    [Fact]
    public async Task InvokeAsync_DoesNotApplyPrivateApiCachePolicyToStaticFiles()
    {
        var context = CreateContext("/styles.css");

        await InvokeAsync(context);

        Assert.False(context.Response.Headers.ContainsKey("Cache-Control"));
        Assert.False(context.Response.Headers.ContainsKey("Pragma"));
        Assert.False(context.Response.Headers.ContainsKey("Expires"));
    }

    [Fact]
    public async Task InvokeAsync_CallsNextMiddleware()
    {
        var nextCalled = false;
        var middleware = new ResponseSecurityHeadersMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(CreateContext("/"));

        Assert.True(nextCalled);
    }

    private static DefaultHttpContext CreateContext(string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        return context;
    }

    private static Task InvokeAsync(DefaultHttpContext context) =>
        new ResponseSecurityHeadersMiddleware(_ => Task.CompletedTask).InvokeAsync(context);

    private static void AssertHeader(DefaultHttpContext context, string name, string expected) =>
        Assert.Equal(expected, context.Response.Headers[name].ToString());
}
