using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Xunit;
using ZplStuff.Web.Proofreading;
using ZplStuff.Web.Rendering;

namespace ZplStuff.Web.Tests;

public sealed class BarcodeProofreadEndpointTests
{
    [Fact]
    public async Task BarcodeProofreadEndpoint_ReturnsPassedWhenRenderedBarcodeMatchesZpl()
    {
        await using var host = await ProofreadHost.CreateAsync();
        const string zpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDABC123456789^FS^XZ";
        var imageBase64 = Assert.Single(
            LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203)).ImagesBase64);

        using var response = await host.Client.PostAsJsonAsync(
            "/api/preview/proofread",
            new { imageBase64, zpl, labelIndex = 0 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var report = payload.RootElement.GetProperty("report");
        Assert.Equal("passed", report.GetProperty("verdict").GetString());
        Assert.Equal(1, report.GetProperty("expectedCount").GetInt32());
        Assert.Equal(1, report.GetProperty("matchedCount").GetInt32());
    }

    [Fact]
    public async Task BarcodeProofreadEndpoint_RejectsMismatchedBarcodeValue()
    {
        await using var host = await ProofreadHost.CreateAsync();
        const string renderedZpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDACTUAL123456^FS^XZ";
        const string sourceZpl = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDEXPECTED123456^FS^XZ";
        var imageBase64 = Assert.Single(
            LocalZplRenderer.Render(new RenderRequest(renderedZpl, 4, 2, 203)).ImagesBase64);

        using var response = await host.Client.PostAsJsonAsync(
            "/api/preview/proofread",
            new { imageBase64, zpl = sourceZpl, labelIndex = 0 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var report = payload.RootElement.GetProperty("report");
        Assert.Equal("failed", report.GetProperty("verdict").GetString());
        Assert.Equal(1, report.GetProperty("missingCount").GetInt32());
        Assert.Equal(1, report.GetProperty("unexpectedCount").GetInt32());
    }

    [Fact]
    public async Task BarcodeProofreadEndpoint_UsesOnlySelectedLabelFromMultiLabelZpl()
    {
        await using var host = await ProofreadHost.CreateAsync();
        const string firstLabel = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDFIRST123456^FS^XZ";
        const string secondLabel = "^XA^FO20,20^BY2,3,100^BCN,100,Y,N,N^FDSECOND12345^FS^XZ";
        var zpl = firstLabel + secondLabel;
        var images = LocalZplRenderer.Render(new RenderRequest(zpl, 4, 2, 203)).ImagesBase64;

        using var response = await host.Client.PostAsJsonAsync(
            "/api/preview/proofread",
            new { imageBase64 = images[1], zpl, labelIndex = 1 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var report = payload.RootElement.GetProperty("report");
        Assert.Equal("passed", report.GetProperty("verdict").GetString());
        Assert.Equal(1, report.GetProperty("expectedCount").GetInt32());
        Assert.Equal("SECOND12345", report.GetProperty("findings")[0].GetProperty("value").GetString());
    }

    [Fact]
    public async Task BarcodeProofreadEndpoint_RejectsNegativeLabelIndexBeforeImageDecode()
    {
        await using var host = await ProofreadHost.CreateAsync();

        using var response = await host.Client.PostAsJsonAsync(
            "/api/preview/proofread",
            new { imageBase64 = "not-base64", zpl = "^XA^XZ", labelIndex = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Contains("negative", payload.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public async Task BarcodeProofreadEndpoint_RejectsOversizeZplBeforeImageDecode()
    {
        await using var host = await ProofreadHost.CreateAsync();

        using var response = await host.Client.PostAsJsonAsync(
            "/api/preview/proofread",
            new { imageBase64 = "not-base64", zpl = new string('A', 1_000_001), labelIndex = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Contains("1 MB", payload.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public async Task BarcodeProofreadEndpoint_RejectsTooManyZplBarcodeFieldsBeforeImageDecode()
    {
        await using var host = await ProofreadHost.CreateAsync();
        var zpl = "^XA"
            + string.Concat(Enumerable.Repeat("^BCN,100,Y,N,N^FDVALUE^FS", 2_001))
            + "^XZ";

        using var response = await host.Client.PostAsJsonAsync(
            "/api/preview/proofread",
            new { imageBase64 = "not-base64", zpl, labelIndex = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Contains("2,000", payload.RootElement.GetProperty("error").GetString());
    }

    private sealed class ProofreadHost : IAsyncDisposable
    {
        private readonly WebApplication app;
        public HttpClient Client { get; }

        private ProofreadHost(WebApplication application)
        {
            app = application;
            Client = application.GetTestClient();
        }

        public static async Task<ProofreadHost> CreateAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            var application = builder.Build();
            application.MapBarcodeProofreadEndpoints();
            await application.StartAsync();
            return new ProofreadHost(application);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await app.DisposeAsync();
        }
    }
}
