using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ZplStuff.Web.Security;
using Xunit;

namespace ZplStuff.Web.Tests;

public sealed class ApiRequestRateLimitingTests
{
    [Fact]
    public async Task ExpensiveOperations_AreLimitedToTwentyRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 20; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/preview/render")).StatusCode);

        var rejected = await client.GetAsync("/api/preview/render");

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)rejected.StatusCode);
        Assert.Equal("60", rejected.Headers.GetValues("Retry-After").Single());
    }

    [Fact]
    public async Task GeneralApiOperations_AreLimitedToOneHundredTwentyRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 120; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/templates")).StatusCode);

        var rejected = await client.GetAsync("/api/templates");

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)rejected.StatusCode);
    }

    [Fact]
    public async Task PrinterTestPrint_IsLimitedToThreeRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 3; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/printers/test-print")).StatusCode);

        var rejected = await client.GetAsync("/api/printers/test-print");

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)rejected.StatusCode);
    }

    [Fact]
    public async Task VaultUnlock_IsLimitedToThreeRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 3; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/data/profiles/unlock")).StatusCode);

        var rejected = await client.GetAsync("/api/data/profiles/unlock");

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)rejected.StatusCode);
    }

    [Fact]
    public async Task DifferentApiCategories_HaveIndependentBudgets()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 20; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/preview/render")).StatusCode);

        Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/templates")).StatusCode);
    }

    [Fact]
    public async Task NonApiAssets_AreNotRateLimited()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 130; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/app.js")).StatusCode);
    }

    private static async Task<IHost> CreateHostAsync()
    {
        return await new HostBuilder()
            .ConfigureWebHost(webHost => webHost
                .UseTestServer()
                .ConfigureServices(services => services.AddZplStuffRateLimiting())
                .Configure(application =>
                {
                    application.UseRateLimiter();
                    application.Run(context => context.Response.WriteAsync("ok"));
                }))
            .StartAsync();
    }
}
