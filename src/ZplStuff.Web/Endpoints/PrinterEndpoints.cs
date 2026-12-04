using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using ZplStuff.Web.Printing;

namespace ZplStuff.Web.Endpoints;

public static class PrinterEndpoints
{
    public static void MapPrinterEndpoints(this WebApplication app)
    {
        app.MapGet("/api/printers", async (
            PrinterService printers,
            CancellationToken cancellationToken) =>
            Results.Ok(await printers.GetProfilesAsync(cancellationToken)));

        app.MapPost("/api/printers/profiles", async (
            PrinterProfileSaveRequest request,
            PrinterProfileStore store,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                await store.SaveAsync(request, cancellationToken);
                return Results.Ok(await store.ListAsync(cancellationToken));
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

        app.MapDelete("/api/printers/profiles/{name}", async (
            string name,
            PrinterProfileStore store,
            CancellationToken cancellationToken) =>
        {
            try
            {
                await store.DeleteAsync(name, cancellationToken);
                return Results.Ok(await store.ListAsync(cancellationToken));
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
            catch (KeyNotFoundException exception)
            {
                return Results.NotFound(new { error = exception.Message });
            }
        });

        app.MapPost("/api/printers/test-connection", async (
            PrinterConnectionTestRequest request,
            PrinterService printers,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                return Results.Ok(await printers.TestConnectionAsync(request, cancellationToken));
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
            catch (SocketException)
            {
                return Results.Problem("The printer TCP port could not be reached. Check the host, port and network.", statusCode: 502);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Results.Problem("The printer connection check timed out after three seconds.", statusCode: 504);
            }
        });

        app.MapPost("/api/printers/identify-zebra", async (
            PrinterConnectionTestRequest request,
            PrinterService printers,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                return Results.Ok(await printers.IdentifyZebraAsync(request, cancellationToken));
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
            catch (SocketException)
            {
                return Results.Problem("The printer TCP port could not be reached. Check the host, port and network.", statusCode: 502);
            }
            catch (IOException)
            {
                return Results.Problem("The printer connection ended while reading the identification response.", statusCode: 502);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Results.Problem("The printer identification connection timed out after three seconds.", statusCode: 504);
            }
        });

        app.MapPost("/api/printers/inspect-zebra", async (
            PrinterConnectionTestRequest request,
            PrinterService printers,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                return Results.Ok(await printers.InspectZebraAsync(request, cancellationToken));
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
            catch (SocketException)
            {
                return Results.Problem("The printer TCP port could not be reached. Check the host, port and network.", statusCode: 502);
            }
            catch (IOException)
            {
                return Results.Problem("The printer connection ended while reading the read-only inspection response.", statusCode: 502);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Results.Problem("The Zebra inspection timed out after five seconds.", statusCode: 504);
            }
        });

        app.MapPost("/api/printers/test-print", async (
            PrinterTestPrintRequest request,
            PrinterService printers,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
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
    }
}
