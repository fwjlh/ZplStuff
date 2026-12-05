using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ZplStuff.Web.Endpoints;
using ZplStuff.Web.Proofreading;

namespace ZplStuff.Web.Tests;

public sealed class EndpointRouteTests
{
    [Fact]
    public void MapAllEndpointGroups_RegistersExpectedRoutes()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddHttpClient();
        using var app = builder.Build();

        app.MapSystemEndpoints();
        app.MapRenderingEndpoints();
        app.MapTemplateEndpoints();
        app.MapDatabaseEndpoints();
        app.MapPrinterEndpoints();
        app.MapBarcodeProofreadEndpoints();

        var routes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("/health", routes);
        Assert.Contains("/api/preview/render", routes);
        Assert.Contains("/api/preview/proofread", routes);
        Assert.Contains("/api/verification/labelary", routes);
        Assert.Contains("/api/templates/variables", routes);
        Assert.Contains("/api/templates/validate", routes);
        Assert.Contains("/api/templates/preview", routes);
        Assert.Contains("/api/templates/batch", routes);
        Assert.Contains("/api/templates", routes);
        Assert.Contains("/api/templates/{id}", routes);
        Assert.Contains("/api/templates/{id}/versions", routes);
        Assert.Contains("/api/templates/{id}/versions/{version:int}", routes);
        Assert.Contains("/api/templates/{id}/restore/{version:int}", routes);
        Assert.Contains("/api/data/profiles", routes);
        Assert.Contains("/api/data/profiles/status", routes);
        Assert.Contains("/api/data/profiles/unlock", routes);
        Assert.Contains("/api/data/profiles/lock", routes);
        Assert.Contains("/api/data/profiles/test", routes);
        Assert.Contains("/api/data/profiles/{name}", routes);
        Assert.Contains("/api/data/query", routes);
        Assert.Contains("/api/templates/from-database", routes);
        Assert.Contains("/api/data/excel", routes);
        Assert.Contains("/api/printers", routes);
        Assert.Contains("/api/printers/profiles", routes);
        Assert.Contains("/api/printers/profiles/{name}", routes);
        Assert.Contains("/api/printers/test-connection", routes);
        Assert.Contains("/api/printers/identify-zebra", routes);
        Assert.Contains("/api/printers/inspect-zebra", routes);
        Assert.Contains("/api/printers/test-print", routes);
    }
}
