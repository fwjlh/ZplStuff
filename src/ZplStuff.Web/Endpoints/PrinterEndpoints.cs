using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using ZplStuff.Web.Printing;

namespace ZplStuff.Web.Endpoints;

public static class PrinterEndpoints
{
    public static void MapPrinterEndpoints(this WebApplication app)
    {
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
    }
}
