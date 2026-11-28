using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace ZplStuff.Web.Proofreading;

public static class BarcodeProofreadEndpoints
{
    public static void MapBarcodeProofreadEndpoints(this WebApplication app)
    {
        app.MapPost("/api/preview/proofread", (BarcodeProofreadRequest request) =>
        {
            try
            {
                return Results.Ok(BarcodeProofreader.Scan(request.ImageBase64));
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

public sealed record BarcodeProofreadRequest(string ImageBase64);