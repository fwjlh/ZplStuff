using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ZplStuff.Web.Endpoints;
using ZplStuff.Web.Data;
using ZplStuff.Web.Excel;
using ZplStuff.Web.Printing;
using ZplStuff.Web.Proofreading;
using ZplStuff.Web.Rendering;
using ZplStuff.Web.Security;
using ZplStuff.Web.Templates;

namespace ZplStuff.Web.Tests;

public sealed class EndpointIntegrationTests
{
    private const string ValidPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4////fwAJ+wP9KobjigAAAABJRU5ErkJggg==";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task RenderEndpoint_ReturnsImageForValidRequest_AndBadRequestForInvalidDimensions()
    {
        await using var host = await TestHost.CreateAsync();
        using var success = await host.Client.PostAsJsonAsync(
            "/api/preview/render",
            new { zpl = "^XA^FO20,20^A0N,30,30^FDHello^FS^XZ", widthInches = 2, heightInches = 1, dpi = 203 });

        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        using var payload = JsonDocument.Parse(await success.Content.ReadAsStringAsync());
        Assert.True(payload.RootElement.GetProperty("imagesBase64").GetArrayLength() > 0);

        using var invalid = await host.Client.PostAsJsonAsync(
            "/api/preview/render",
            new { zpl = "^XA^XZ", widthInches = 0, heightInches = 1, dpi = 203 });

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task BarcodeProofreadEndpoint_ReturnsPassedWhenRenderedBarcodeMatchesZpl()
    {
        await using var host = await TestHost.CreateAsync();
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
        await using var host = await TestHost.CreateAsync();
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
        await using var host = await TestHost.CreateAsync();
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
    public async Task TemplateEndpoints_SaveReadVersionRestoreAndDeleteOverHttp()
    {
        await using var host = await TestHost.CreateAsync();
        var first = new
        {
            id = (string?)null,
            name = "Integration template",
            zpl = "^XA^FO10,10^FD{{Name}}^FS^XZ",
            widthInches = 4,
            heightInches = 2,
            dpi = 203,
            sampleData = new Dictionary<string, string?> { ["Name"] = "First" }
        };

        using var savedResponse = await host.Client.PostAsJsonAsync("/api/templates", first);
        Assert.Equal(HttpStatusCode.OK, savedResponse.StatusCode);
        var saved = await savedResponse.Content.ReadFromJsonAsync<TemplatePayload>(JsonOptions);
        Assert.NotNull(saved);
        Assert.Equal(1, saved.Version);

        var second = new
        {
            id = saved.Id,
            name = first.name,
            zpl = "^XA^FO10,10^FD{{Name}} v2^FS^XZ",
            widthInches = first.widthInches,
            heightInches = first.heightInches,
            dpi = first.dpi,
            sampleData = first.sampleData
        };
        using var updatedResponse = await host.Client.PostAsJsonAsync("/api/templates", second);
        Assert.Equal(HttpStatusCode.OK, updatedResponse.StatusCode);
        var updated = await updatedResponse.Content.ReadFromJsonAsync<TemplatePayload>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal(2, updated.Version);

        using var listResponse = await host.Client.GetAsync("/api/templates");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listJson = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(listJson.EnumerateArray(), item => item.GetProperty("id").GetString() == saved.Id);

        using var versionsResponse = await host.Client.GetAsync($"/api/templates/{saved.Id}/versions");
        Assert.Equal(HttpStatusCode.OK, versionsResponse.StatusCode);
        var versions = await versionsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, versions.GetArrayLength());

        using var historicalResponse = await host.Client.GetAsync($"/api/templates/{saved.Id}/versions/1");
        Assert.Equal(HttpStatusCode.OK, historicalResponse.StatusCode);
        var historical = await historicalResponse.Content.ReadFromJsonAsync<TemplatePayload>(JsonOptions);
        Assert.NotNull(historical);
        Assert.Contains("First", historical.Zpl);

        using var invalidVersion = await host.Client.GetAsync($"/api/templates/{saved.Id}/versions/0");
        Assert.Equal(HttpStatusCode.BadRequest, invalidVersion.StatusCode);
        using var missingRestore = await host.Client.PostAsync($"/api/templates/{saved.Id}/restore/99", null);
        Assert.Equal(HttpStatusCode.NotFound, missingRestore.StatusCode);

        using var restoreResponse = await host.Client.PostAsync($"/api/templates/{saved.Id}/restore/1", null);
        Assert.Equal(HttpStatusCode.OK, restoreResponse.StatusCode);
        var restored = await restoreResponse.Content.ReadFromJsonAsync<TemplatePayload>(JsonOptions);
        Assert.NotNull(restored);
        Assert.Equal(3, restored.Version);
        Assert.Equal(historical.Zpl, restored.Zpl);

        using var getResponse = await host.Client.GetAsync($"/api/templates/{saved.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var deleteResponse = await host.Client.DeleteAsync($"/api/templates/{saved.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        using var missingResponse = await host.Client.GetAsync($"/api/templates/{saved.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task TemplateEndpoints_RejectInvalidInputAndReturnNotFoundForUnknownIds()
    {
        await using var host = await TestHost.CreateAsync();
        using var invalidSave = await host.Client.PostAsJsonAsync("/api/templates", new
        {
            id = "not-a-guid",
            name = "",
            zpl = "^XA^XZ",
            widthInches = 4,
            heightInches = 2,
            dpi = 203,
            sampleData = new Dictionary<string, string?>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidSave.StatusCode);

        using var invalidId = await host.Client.GetAsync("/api/templates/not-a-guid");
        Assert.Equal(HttpStatusCode.BadRequest, invalidId.StatusCode);

        var missingId = Guid.NewGuid().ToString("N");
        using var missing = await host.Client.GetAsync($"/api/templates/{missingId}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var missingVersion = await host.Client.GetAsync($"/api/templates/{missingId}/versions/1");
        Assert.Equal(HttpStatusCode.NotFound, missingVersion.StatusCode);
        using var missingDelete = await host.Client.DeleteAsync($"/api/templates/{missingId}");
        Assert.Equal(HttpStatusCode.NotFound, missingDelete.StatusCode);
    }

    [Fact]
    public async Task LabelaryEndpoint_UsesFakeServiceAndReturnsPngMetadata()
    {
        await using var host = await TestHost.CreateAsync();
        using var response = await host.Client.PostAsJsonAsync(
            "/api/verification/labelary?labelIndex=2",
            new { zpl = "^XA^XZ", widthInches = 4, heightInches = 2, dpi = 203 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(ValidPng, payload.RootElement.GetProperty("imageBase64").GetString());
        Assert.Equal(3, payload.RootElement.GetProperty("labelCount").GetInt32());
    }


    [Fact]
    public async Task LabelaryEndpoint_MapsRemoteFailureToBadGateway()
    {
        await using var host = await TestHost.CreateAsync(HttpStatusCode.ServiceUnavailable);
        using var response = await host.Client.PostAsJsonAsync(
            "/api/verification/labelary",
            new { zpl = "^XA^XZ", widthInches = 4, heightInches = 2, dpi = 203 });

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task LabelaryEndpoint_MapsRemoteTimeoutToGatewayTimeout()
    {
        await using var host = await TestHost.CreateAsync(timeout: true);
        using var response = await host.Client.PostAsJsonAsync(
            "/api/verification/labelary",
            new { zpl = "^XA^XZ", widthInches = 4, heightInches = 2, dpi = 203 });

        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
    }

    [Fact]
    public async Task LabelaryEndpoint_RejectsOutOfRangeLabelIndexWithoutCallingRemoteService()
    {
        await using var host = await TestHost.CreateAsync(timeout: true);
        using var response = await host.Client.PostAsJsonAsync(
            "/api/verification/labelary?labelIndex=100",
            new { zpl = "^XA^XZ", widthInches = 4, heightInches = 2, dpi = 203 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }


    [Fact]
    public async Task DatabaseProfileEndpoints_ReturnStatusAndRejectWeakMasterPassword()
    {
        await using var host = await TestHost.CreateAsync();
        using var status = await host.Client.GetAsync("/api/data/profiles/status");
        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        using var initial = JsonDocument.Parse(await status.Content.ReadAsStringAsync());
        Assert.False(initial.RootElement.GetProperty("isUnlocked").GetBoolean());

        using var unlock = await host.Client.PostAsJsonAsync(
            "/api/data/profiles/unlock", new { password = "short" });
        Assert.Equal(HttpStatusCode.BadRequest, unlock.StatusCode);

        using var lockedSave = await host.Client.PostAsJsonAsync(
            "/api/data/profiles", new { name = "Warehouse", provider = "Sqlite", connectionString = "Data Source=warehouse.db" });
        Assert.Equal(HttpStatusCode.Conflict, lockedSave.StatusCode);

        using var profiles = await host.Client.GetAsync("/api/data/profiles");
        Assert.Equal(HttpStatusCode.OK, profiles.StatusCode);

        using var invalidTest = await host.Client.PostAsJsonAsync(
            "/api/data/profiles/test", new { name = "" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidTest.StatusCode);

        using var invalidQuery = await host.Client.PostAsJsonAsync(
            "/api/data/query", new { connectionName = "", query = "", parameters = new Dictionary<string, string?>() });
        Assert.Equal(HttpStatusCode.BadRequest, invalidQuery.StatusCode);

        using var invalidDatabaseBatch = await host.Client.PostAsJsonAsync(
            "/api/templates/from-database", new
            {
                connectionName = "",
                query = "",
                parameters = new Dictionary<string, string?>(),
                template = "^XA^XZ"
            });
        Assert.Equal(HttpStatusCode.BadRequest, invalidDatabaseBatch.StatusCode);

        using var locked = await host.Client.PostAsync("/api/data/profiles/lock", null);
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
    }

    [Fact]
    public async Task PrinterProfileEndpoints_SaveValidateListAndDeleteOverHttp()
    {
        await using var host = await TestHost.CreateAsync();
        using var invalid = await host.Client.PostAsJsonAsync(
            "/api/printers/profiles", new { name = "Bad Name", host = "localhost", port = 9100 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var saved = await host.Client.PostAsJsonAsync(
            "/api/printers/profiles", new { name = "Office", host = "localhost", port = 9100 });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        using var listed = await host.Client.GetAsync("/api/printers");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        using var profiles = JsonDocument.Parse(await listed.Content.ReadAsStringAsync());
        Assert.Contains(profiles.RootElement.EnumerateArray(),
            profile => profile.GetProperty("name").GetString() == "Office");

        using var missingDelete = await host.Client.DeleteAsync("/api/printers/profiles/Missing");
        Assert.Equal(HttpStatusCode.NotFound, missingDelete.StatusCode);

        using var deleted = await host.Client.DeleteAsync("/api/printers/profiles/Office");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
    }


    [Fact]
    public async Task TemplateProcessingEndpoints_InspectValidatePreviewAndBatchOverHttp()
    {
        await using var host = await TestHost.CreateAsync();
        const string template = "^XA^FO20,20^A0N,30,30^FD{{Name}}^FS^XZ";
        var values = new Dictionary<string, string?> { ["Name"] = "Preview" };

        using var variables = await host.Client.PostAsJsonAsync(
            "/api/templates/variables", new { zpl = template });
        Assert.Equal(HttpStatusCode.OK, variables.StatusCode);

        using var validation = await host.Client.PostAsJsonAsync(
            "/api/templates/validate", new { template, values });
        Assert.Equal(HttpStatusCode.OK, validation.StatusCode);

        using var preview = await host.Client.PostAsJsonAsync(
            "/api/templates/preview",
            new { template, values, widthInches = 2, heightInches = 1, dpi = 203 });
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        using var previewJson = JsonDocument.Parse(await preview.Content.ReadAsStringAsync());
        Assert.True(previewJson.RootElement.GetProperty("imagesBase64").GetArrayLength() > 0);

        using var invalidPreview = await host.Client.PostAsJsonAsync(
            "/api/templates/preview",
            new { template, values, widthInches = 0, heightInches = 1, dpi = 203 });
        Assert.Equal(HttpStatusCode.BadRequest, invalidPreview.StatusCode);

        IReadOnlyList<IReadOnlyDictionary<string, string?>> rows =
        [
            new Dictionary<string, string?> { ["Name"] = "One" },
            new Dictionary<string, string?> { ["Name"] = "Two" }
        ];
        using var batch = await host.Client.PostAsJsonAsync(
            "/api/templates/batch", new { template, rows });
        Assert.Equal(HttpStatusCode.OK, batch.StatusCode);
    }

    [Fact]
    public async Task ExcelAndPrinterEndpoints_ReturnClientErrorsForInvalidRequests()
    {
        await using var host = await TestHost.CreateAsync();
        using var multipart = new MultipartFormDataContent();
        var workbook = new ByteArrayContent(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        multipart.Add(workbook, "file", "invalid.xlsx");
        using var excel = await host.Client.PostAsync("/api/data/excel", multipart);
        Assert.Equal(HttpStatusCode.BadRequest, excel.StatusCode);

        using var print = await host.Client.PostAsJsonAsync(
            "/api/printers/test-print",
            new { profileName = "Office", zpl = "^XA^XZ", confirmed = false });
        Assert.Equal(HttpStatusCode.BadRequest, print.StatusCode);
    }


    [Fact]
    public async Task HealthEndpoint_ReturnsApplicationStatus()
    {
        await using var host = await TestHost.CreateAsync();
        using var response = await host.Client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ok", json.RootElement.GetProperty("status").GetString());
        Assert.Equal("ZplStuff", json.RootElement.GetProperty("application").GetString());
    }

    [Fact]
    public async Task DatabaseProfileEndpoints_UnlockSaveListDeleteAndLockOverHttp()
    {
        await using var host = await TestHost.CreateAsync();
        using var unlock = await host.Client.PostAsJsonAsync(
            "/api/data/profiles/unlock", new { password = "correct horse battery staple" });
        Assert.Equal(HttpStatusCode.OK, unlock.StatusCode);

        using var saved = await host.Client.PostAsJsonAsync(
            "/api/data/profiles",
            new { name = "Warehouse", provider = "Sqlite", connectionString = "Data Source=warehouse.db" });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        using var listed = await host.Client.GetAsync("/api/data/profiles");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        using var profiles = JsonDocument.Parse(await listed.Content.ReadAsStringAsync());
        Assert.Contains(profiles.RootElement.EnumerateArray(),
            profile => profile.GetProperty("name").GetString() == "Warehouse");

        using var deleted = await host.Client.DeleteAsync("/api/data/profiles/Warehouse");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

        using var locked = await host.Client.PostAsync("/api/data/profiles/lock", null);
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
    }

    private sealed record TemplatePayload(string Id, int Version, string Zpl);

    private sealed class TestHost : IAsyncDisposable
    {
        private readonly WebApplication app;
        private readonly string dataDirectory;
        public HttpClient Client { get; }

        private TestHost(WebApplication app, string dataDirectory)
        {
            this.app = app;
            this.dataDirectory = dataDirectory;
            Client = app.GetTestClient();
        }

        public static async Task<TestHost> CreateAsync(HttpStatusCode labelaryStatus = HttpStatusCode.OK, bool timeout = false)
        {
            var directory = Path.Combine(Path.GetTempPath(), "ZplStuff.EndpointTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = "Development",
                ContentRootPath = directory
            });
            builder.WebHost.UseTestServer();
            builder.Services.AddSingleton(new TemplateDefinitionStore(directory));
            builder.Services.AddSingleton(_ => new DatabaseProfileStore(directory));
            builder.Services.AddSingleton<DatabaseQueryService>();
            builder.Services.AddSingleton<ExcelWorkbookReader>();
            builder.Services.AddSingleton(_ => new PrinterProfileStore(directory));
            builder.Services.AddSingleton<PrinterService>();
            builder.Services.AddHttpClient("Labelary").ConfigurePrimaryHttpMessageHandler(() => new FakeLabelaryHandler(labelaryStatus, timeout));
            var app = builder.Build();
            app.UseMiddleware<LoopbackOnlyMiddleware>();
            app.MapTemplateEndpoints();
            app.MapDatabaseEndpoints();
            app.MapPrinterEndpoints();
            app.MapRenderingEndpoints();
            app.MapBarcodeProofreadEndpoints();
            app.MapSystemEndpoints();
            await app.StartAsync();
            return new TestHost(app, directory);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await app.DisposeAsync();
            if (Directory.Exists(dataDirectory))
                Directory.Delete(dataDirectory, recursive: true);
        }
    }

    private sealed class FakeLabelaryHandler(HttpStatusCode status, bool timeout) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (timeout)
                return Task.FromException<HttpResponseMessage>(new TaskCanceledException("Simulated Labelary timeout."));
            var response = new HttpResponseMessage(status)
            {
                Content = new ByteArrayContent(Convert.FromBase64String(ValidPng))
            };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            if (response.IsSuccessStatusCode)
                response.Headers.Add("X-Total-Count", "3");
            return Task.FromResult(response);
        }
    }
}
