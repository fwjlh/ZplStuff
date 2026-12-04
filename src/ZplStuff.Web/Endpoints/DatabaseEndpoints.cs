using System.Data.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using ZplStuff.Core;
using ZplStuff.Web.Data;
using ZplStuff.Web.Excel;

namespace ZplStuff.Web.Endpoints;

public static class DatabaseEndpoints
{
    public static void MapDatabaseEndpoints(this WebApplication app)
    {
        app.MapPost("/api/data/profiles/unlock", async (
            DatabaseProfileUnlockRequest request,
            DatabaseProfileStore store,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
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
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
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
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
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
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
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
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                var data = await databases.QueryAsync(
                    new DatabaseQueryRequest(request.ConnectionName, request.Query, request.Parameters),
                    cancellationToken);
                var batch = ZplTemplateBatchRenderer.Render(request.Template, data.Rows, cancellationToken);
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

        app.MapPost("/api/data/excel", (IFormFile file, ExcelWorkbookReader reader, CancellationToken cancellationToken) =>
        {
            if (file is null || file.Length is <= 0 or > 10_000_000)
                return Results.BadRequest(new { error = "Choose a non-empty Excel workbook no larger than 10 MB." });
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var stream = file.OpenReadStream();
                return Results.Ok(reader.Read(stream, file.FileName, cancellationToken));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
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
    }
}
