using System.Data.Common;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http.Features;
using ZplStuff.Core;
using ZplStuff.Web.Data;
using ZplStuff.Web.Excel;
using ZplStuff.Web.Printing;
using ZplStuff.Web.Rendering;
using ZplStuff.Web.Templates;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 11_000_000);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 11_000_000);
builder.Services.AddHttpClient("Labelary", client => client.Timeout = TimeSpan.FromSeconds(30));

var dataDirectory = builder.Configuration["ZplStuff:DataDirectory"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data");
builder.Services.AddSingleton<TemplateDefinitionStore>(_ => new TemplateDefinitionStore(dataDirectory));
builder.Services.AddSingleton<DatabaseProfileStore>(_ => new DatabaseProfileStore(dataDirectory));
builder.Services.AddSingleton<DatabaseQueryService>();
builder.Services.AddSingleton<ExcelWorkbookReader>();
builder.Services.AddSingleton<PrinterService>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { status = "ok", application = "ZplStuff" }));

app.MapGet("/api/templates", async (
    TemplateDefinitionStore templates,
    CancellationToken cancellationToken) =>
    Results.Ok(await templates.ListAsync(cancellationToken)));

app.MapGet("/api/templates/{id}", async (
    string id,
    TemplateDefinitionStore templates,
    CancellationToken cancellationToken) =>
{
    try
    {
        var definition = await templates.GetAsync(id, cancellationToken);
        return definition is null ? Results.NotFound() : Results.Ok(definition);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/api/templates", async (
    TemplateSaveRequest request,
    TemplateDefinitionStore templates,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await templates.SaveAsync(request, cancellationToken));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (InvalidOperationException exception)
    {
        return Results.UnprocessableEntity(new { error = exception.Message });
    }
});

app.MapGet("/api/templates/{id}/versions", async (
    string id,
    TemplateDefinitionStore templates,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await templates.ListVersionsAsync(id, cancellationToken));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapGet("/api/templates/{id}/versions/{version:int}", async (
    string id,
    int version,
    TemplateDefinitionStore templates,
    CancellationToken cancellationToken) =>
{
    try
    {
        var definition = await templates.GetVersionAsync(id, version, cancellationToken);
        return definition is null ? Results.NotFound() : Results.Ok(definition);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/api/templates/{id}/restore/{version:int}", async (
    string id,
    int version,
    TemplateDefinitionStore templates,
    CancellationToken cancellationToken) =>
{
    try
    {
        var historical = await templates.GetVersionAsync(id, version, cancellationToken);
        if (historical is null)
            return Results.NotFound();

        var restored = await templates.SaveAsync(new TemplateSaveRequest(
            id,
            historical.Name,
            historical.Zpl,
            historical.WidthInches,
            historical.HeightInches,
            historical.Dpi,
            historical.SampleData), cancellationToken);
        return Results.Ok(restored);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (InvalidOperationException exception)
    {
        return Results.UnprocessableEntity(new { error = exception.Message });
    }
});

app.MapPost("/api/data/profiles/unlock", async (
    DatabaseProfileUnlockRequest request,
    DatabaseProfileStore store,
    CancellationToken cancellationToken) =>
{
    try
    {
        await store.UnlockAsync(request.Password, cancellationToken);
        return Results.Ok(store.GetStatus());
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (InvalidDataException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/api/data/profiles/lock", async (
    DatabaseProfileStore store,
    CancellationToken cancellationToken) =>
{
    await store.LockAsync(cancellationToken);
    return Results.Ok(store.GetStatus());
});

app.MapPost("/api/data/profiles", async (
    DatabaseProfileSaveRequest request,
    DatabaseProfileStore store,
    CancellationToken cancellationToken) =>
{
    try
    {
        await store.SaveProfileAsync(request, cancellationToken);
        return Results.Ok(store.ListProfiles());
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (InvalidOperationException exception)
    {
        return Results.Conflict(new { error = exception.Message });
    }
});

app.MapDelete("/api/data/profiles/{name}", async (
    string name,
    DatabaseProfileStore store,
    CancellationToken cancellationToken) =>
{
    try
    {
        await store.DeleteProfileAsync(name, cancellationToken);
        return Results.Ok(store.ListProfiles());
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (KeyNotFoundException exception)
    {
        return Results.NotFound(new { error = exception.Message });
    }
    catch (InvalidOperationException exception)
    {
        return Results.Conflict(new { error = exception.Message });
    }
});

app.MapPost("/api/data/profiles/test", async (
    DatabaseProfileTestRequest request,
    DatabaseQueryService service,
    CancellationToken cancellationToken) =>
{
    try
    {
        await service.TestConnectionAsync(request.Name, cancellationToken);
        return Results.Ok(new { success = true, message = "Connection test succeeded." });
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (DbException)
    {
        return Results.Problem("The database connection test failed. Check the provider, network and credentials.", statusCode: 502);
    }
});

app.MapGet("/api/data/profiles/status", (DatabaseProfileStore store) =>
    Results.Ok(store.GetStatus()));

app.MapGet("/api/data/profiles", (DatabaseQueryService databases) =>
    Results.Ok(databases.GetProfiles()));

app.MapPost("/api/data/query", async (
    DatabaseQueryRequest request,
    DatabaseQueryService databases,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await databases.QueryAsync(request, cancellationToken));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (InvalidOperationException exception)
    {
        return Results.UnprocessableEntity(new { error = exception.Message });
    }
    catch (DbException)
    {
        return Results.Problem("The database query failed. Check the profile, permissions and SQL.", statusCode: 502);
    }
});

app.MapPost("/api/templates/from-database", async (
    DatabaseTemplateRequest request,
    DatabaseQueryService databases,
    CancellationToken cancellationToken) =>
{
    try
    {
        var data = await databases.QueryAsync(
            new DatabaseQueryRequest(request.ConnectionName, request.Query, request.Parameters),
            cancellationToken);
        var batch = ZplTemplateBatchRenderer.Render(request.Template, data.Rows);
        return Results.Ok(batch);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (InvalidOperationException exception)
    {
        return Results.UnprocessableEntity(new { error = exception.Message });
    }
    catch (DbException)
    {
        return Results.Problem("The database-to-template operation failed. Check the profile, permissions and SQL.", statusCode: 502);
    }
});

app.MapPost("/api/data/excel", (IFormFile file, ExcelWorkbookReader reader) =>
{
    try
    {
        using var stream = file.OpenReadStream();
        return Results.Ok(reader.Read(stream, file.FileName));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (Exception exception) when (exception is not OutOfMemoryException)
    {
        app.Logger.LogWarning("Excel import failed ({ExceptionType}).", exception.GetType().Name);
        return Results.BadRequest(new { error = "The workbook could not be read. Check that it is a valid, unencrypted .xls or .xlsx file." });
    }
}).DisableAntiforgery();

app.MapGet("/api/printers", (PrinterService printers) =>
    Results.Ok(printers.GetProfiles()));

app.MapPost("/api/printers/test-print", async (
    PrinterTestPrintRequest request,
    PrinterService printers,
    CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await printers.SendTestLabelAsync(request, cancellationToken));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (SocketException)
    {
        return Results.Problem("The printer connection failed. Check the configured host, port and network.", statusCode: 502);
    }
    catch (IOException)
    {
        return Results.Problem("The printer connection ended before the test label was fully sent.", statusCode: 502);
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
        return Results.Problem("The printer connection timed out after five seconds.", statusCode: 504);
    }
});

app.MapPost("/api/preview/render", (RenderRequest request) =>
{
    try
    {
        return Results.Ok(LocalZplRenderer.Render(request));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (Exception exception)
    {
        app.Logger.LogError("Local ZPL rendering failed ({ExceptionType}).", exception.GetType().Name);
        return Results.Problem("The local renderer could not process this label.", statusCode: 422);
    }
});

app.MapPost("/api/templates/preview", (TemplatePreviewRequest request) =>
{
    try
    {
        var substitution = ZplTemplateRenderer.Render(request.Template, request.Values);
        var rendering = LocalZplRenderer.Render(new RenderRequest(
            substitution.Zpl, request.WidthInches, request.HeightInches, request.Dpi));
        return Results.Ok(new
        {
            rendering.ImagesBase64,
            rendering.Warnings,
            rendering.UnsupportedCommands,
            substitution.MissingVariables,
            substitution.UnusedVariables
        });
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/api/templates/batch", (TemplateBatchRequest request) =>
{
    try
    {
        return Results.Ok(ZplTemplateBatchRenderer.Render(request.Template, request.Rows));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/api/verification/labelary", async (
    RenderRequest request,
    IHttpClientFactory clients,
    CancellationToken cancellationToken) =>
{
    try
    {
        var result = await LabelaryVerifier.VerifyAsync(
            clients.CreateClient("Labelary"), request, cancellationToken);
        return Results.Ok(result);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (HttpRequestException exception)
    {
        app.Logger.LogWarning("Labelary verification failed: {Reason}", exception.Message);
        return Results.Problem("Labelary could not verify this label. Check the ZPL and try again.", statusCode: 502);
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
        return Results.Problem("Labelary verification timed out after 30 seconds.", statusCode: 504);
    }
});

app.Run();
