using System.Net;
using Microsoft.AspNetCore.Http;
using ZplStuff.Web.Security;
using Xunit;

namespace ZplStuff.Web.Tests;

public sealed class LoopbackOnlyMiddlewareTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("localhost")]
    [InlineData("[::1]")]
    [InlineData("[::ffff:127.0.0.1]")]
    public async Task InvokeAsync_LoopbackHostAndClient_AllowsRequest(string host)
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext(host, IPAddress.Loopback);

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }


    [Fact]
    public async Task InvokeAsync_MappedIpv4LoopbackClient_AllowsRequest()
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("localhost", IPAddress.Parse("::ffff:127.0.0.1"));

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_NonLoopbackClient_RejectsRequest()
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("127.0.0.1", IPAddress.Parse("192.168.1.20"));

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_NonLoopbackHost_RejectsRequest()
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("attacker.example", IPAddress.Loopback);

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_MissingClientAddress_RejectsRequest()
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("localhost", null);

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("https://attacker.example")]
    [InlineData("http://192.168.1.20")]
    [InlineData("null")]
    public async Task InvokeAsync_NonLoopbackOrigin_RejectsRequest(string origin)
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("localhost", IPAddress.Loopback);
        context.Request.Headers["Origin"] = origin;

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_LoopbackOrigin_AllowsRequest()
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("localhost:5173", IPAddress.Loopback);
        context.Request.Headers["Origin"] = "http://localhost:5173";
        context.Request.Headers["Sec-Fetch-Site"] = "same-origin";

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }

    [Theory]
    [InlineData("http://localhost:5174")]
    [InlineData("https://localhost:5173")]
    [InlineData("http://127.0.0.1:5173")]
    public async Task InvokeAsync_DifferentLoopbackOrigin_RejectsRequest(string origin)
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("localhost:5173", IPAddress.Loopback);
        context.Request.Headers["Origin"] = origin;
        context.Request.Headers["Sec-Fetch-Site"] = "same-site";

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }
    [Theory]
    [InlineData("http://localhost/path")]
    [InlineData("http://localhost/?query=1")]
    [InlineData("http://localhost/#fragment")]
    [InlineData("http://user@localhost")]
    public async Task InvokeAsync_NonOriginUriComponents_RejectRequest(string origin)
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });
        var context = CreateContext("localhost", IPAddress.Loopback);
        context.Request.Headers["Origin"] = origin;
        await middleware.InvokeAsync(context);
        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_MultipleOriginValues_RejectRequest()
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });
        var context = CreateContext("localhost", IPAddress.Loopback);
        context.Request.Headers.Append("Origin", "http://localhost");
        context.Request.Headers.Append("Origin", "http://localhost");
        await middleware.InvokeAsync(context);
        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task InvokeAsync_StateChangingRequestWithoutOrigin_RejectsRequest(string method)
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("localhost", IPAddress.Loopback);
        context.Request.Method = method;

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    public async Task InvokeAsync_SafeRequestWithoutOrigin_RemainsAllowed(string method)
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("localhost", IPAddress.Loopback);
        context.Request.Method = method;

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_MultipleFetchSiteValues_RejectRequest()
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });
        var context = CreateContext("localhost", IPAddress.Loopback);
        context.Request.Headers.Append("Sec-Fetch-Site", "same-origin");
        context.Request.Headers.Append("Sec-Fetch-Site", "cross-site");
        await middleware.InvokeAsync(context);
        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("same-site")]
    [InlineData("cross-site")]
    public async Task InvokeAsync_UnrecognisedFetchSite_RejectRequest(string fetchSite)
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });
        var context = CreateContext("localhost", IPAddress.Loopback);
        context.Request.Headers["Sec-Fetch-Site"] = fetchSite;
        await middleware.InvokeAsync(context);
        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_CrossSiteFetch_RejectsRequest()
    {
        var nextCalled = false;
        var middleware = new LoopbackOnlyMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var context = CreateContext("localhost", IPAddress.Loopback);
        context.Request.Headers["Sec-Fetch-Site"] = "cross-site";

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    private static DefaultHttpContext CreateContext(string host, IPAddress? remoteAddress)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Host = new HostString(host);
        context.Connection.RemoteIpAddress = remoteAddress;
        return context;
    }
}
