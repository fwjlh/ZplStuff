using System.Net;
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
    public async Task BarcodeProofreading_IsLimitedToTenRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 10; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/preview/proofread")).StatusCode);

        Assert.Equal(StatusCodes.Status429TooManyRequests,
            (int)(await client.GetAsync("/api/preview/proofread")).StatusCode);
    }

    [Theory]
    [InlineData("/api/templates/variables")]
    [InlineData("/api/templates/validate")]
    public async Task TemplateAnalysis_IsLimitedToTwentyRequestsPerMinute(string path)
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 20; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync(path)).StatusCode);

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)(await client.GetAsync(path)).StatusCode);
    }


    [Fact]
    public async Task TemplateAnalysisRoutes_ShareTheResourceIntensiveBudget()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 10; index++)
        {
            Assert.Equal(StatusCodes.Status200OK,
                (int)(await client.GetAsync("/api/templates/variables")).StatusCode);
            Assert.Equal(StatusCodes.Status200OK,
                (int)(await client.GetAsync("/api/templates/validate")).StatusCode);
        }

        Assert.Equal(StatusCodes.Status429TooManyRequests,
            (int)(await client.GetAsync("/api/templates/variables")).StatusCode);
    }

    [Fact]
    public async Task BarcodeProofreading_HasAnIndependentBudgetFromRendering()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 10; index++)
            Assert.Equal(StatusCodes.Status200OK,
                (int)(await client.GetAsync("/api/preview/proofread")).StatusCode);

        for (var index = 0; index < 20; index++)
            Assert.Equal(StatusCodes.Status200OK,
                (int)(await client.GetAsync("/api/preview/render")).StatusCode);
    }

    [Fact]
    public async Task GeneralApiOperations_AreLimitedToOneHundredTwentyRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 120; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/general")).StatusCode);

        var rejected = await client.GetAsync("/api/general");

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


    [Fact]
    public async Task PrinterDiscoveryProbes_AreLimitedToTenRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 10; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/printers/inspect-zebra")).StatusCode);

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)(await client.GetAsync("/api/printers/inspect-zebra")).StatusCode);
    }

    [Fact]
    public async Task DatabaseConnectionTests_AreLimitedToFiveRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 5; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/data/profiles/test")).StatusCode);

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)(await client.GetAsync("/api/data/profiles/test")).StatusCode);
    }

    [Fact]
    public async Task ProfileMutations_AreLimitedToTwentyRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 20; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/printers/profiles")).StatusCode);

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)(await client.GetAsync("/api/printers/profiles")).StatusCode);
    }

    [Fact]
    public async Task TemplateOperations_AreLimitedToThirtyRequestsPerMinute()
    {
        using var host = await CreateHostAsync();
        var client = host.GetTestClient();

        for (var index = 0; index < 30; index++)
            Assert.Equal(StatusCodes.Status200OK, (int)(await client.GetAsync("/api/templates")).StatusCode);

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)(await client.GetAsync("/api/templates")).StatusCode);
    }

    [Fact]
    public void ClientIdentity_UsesOneOfTwoHundredFiftySixBoundedBuckets()
    {
        var key = ApiRequestRateLimiting.GetClientKey(IPAddress.Parse("203.0.113.7"));

        Assert.StartsWith("bucket-", key);
        Assert.InRange(int.Parse(key["bucket-".Length..]), 0, 255);
    }

    [Fact]
    public void ClientIdentity_NormalizesIpv4MappedIpv6()
    {
        var ipv4 = ApiRequestRateLimiting.GetClientKey(IPAddress.Parse("203.0.113.7"));
        var mapped = ApiRequestRateLimiting.GetClientKey(IPAddress.Parse("::ffff:203.0.113.7"));

        Assert.Equal(ipv4, mapped);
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
