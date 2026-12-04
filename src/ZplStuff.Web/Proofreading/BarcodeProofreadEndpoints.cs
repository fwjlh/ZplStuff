using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace ZplStuff.Web.Proofreading;

public static class BarcodeProofreadEndpoints
{
    public static void MapBarcodeProofreadEndpoints(this WebApplication app)
    {
        app.MapPost("/api/preview/proofread", (BarcodeProofreadRequest request, CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A proof-read request is required." });
            if (request.LabelIndex < 0)
                return Results.BadRequest(new { error = "The label index cannot be negative." });
            if (request.Zpl?.Length > 1_000_000)
                return Results.BadRequest(new { error = "The ZPL source exceeds the 1 MB barcode-analysis limit." });

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var expected = ZplStuff.Core.ZplBarcodeExpectationExtractor.Extract(request.Zpl, request.LabelIndex);
                cancellationToken.ThrowIfCancellationRequested();
                var scan = BarcodeProofreader.Scan(request.ImageBase64, cancellationToken);
                var report = BarcodeProofreadComparator.Compare(expected, scan.Barcodes, cancellationToken);
                return Results.Ok(new
                {
                    scan.IsReadable,
                    scan.Barcodes,
                    Report = report
                });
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
                app.Logger.LogError(
                    "Barcode proof-reading failed ({ExceptionType}).",
                    exception.GetType().Name);
                return Results.Problem(
                    "The rendered image could not be proof-read.",
                    statusCode: 422);
            }
        });
    }
}

public sealed record BarcodeProofreadRequest(string ImageBase64, string? Zpl, int LabelIndex = 0);