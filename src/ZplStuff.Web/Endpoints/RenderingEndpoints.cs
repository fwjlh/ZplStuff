using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using System.Net.Http;
using ZplStuff.Core;
using ZplStuff.Web.Rendering;

namespace ZplStuff.Web.Endpoints;

public static class RenderingEndpoints
{
    public static void MapRenderingEndpoints(this WebApplication app)
    {
        app.MapPost("/api/preview/render", (RenderRequest request, CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            cancellationToken.ThrowIfCancellationRequested();
            var inspection = ZplInspector.Inspect(request.Zpl ?? string.Empty, cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var rendering = LocalZplRenderer.Render(request, cancellationToken);
                return Results.Ok(new
                {
                    rendering.ImagesBase64,
                    rendering.Warnings,
                    rendering.UnsupportedCommands,
                    Diagnostics = inspection.Diagnostics
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message, diagnostics = inspection.Diagnostics });
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                app.Logger.LogError("Local ZPL rendering failed ({ExceptionType}).", exception.GetType().Name);
                return Results.Problem(
                    "The local renderer could not process this label.",
                    statusCode: 422,
                    extensions: new Dictionary<string, object?> { ["diagnostics"] = inspection.Diagnostics });
            }
        });

        app.MapPost("/api/templates/variables", (TemplateVariableInspectionRequest request, CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Results.Ok(ZplTemplateVariableInspector.Inspect(request.Zpl, cancellationToken));
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

        app.MapPost("/api/templates/validate", (TemplateValidationRequest request, CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Results.Ok(ZplTemplateValidator.Validate(request.Template, request.Values, cancellationToken));
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

        app.MapPost("/api/templates/preview", (TemplatePreviewRequest request, CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                var substitution = ZplTemplateRenderer.Render(request.Template, request.Values, cancellationToken);
                var rendering = LocalZplRenderer.Render(new RenderRequest(
                    substitution.Zpl, request.WidthInches, request.HeightInches, request.Dpi), cancellationToken);
                return Results.Ok(new
                {
                    rendering.ImagesBase64,
                    rendering.Warnings,
                    rendering.UnsupportedCommands,
                    RenderedZpl = substitution.Zpl,
                    substitution.MissingVariables,
                    substitution.UnusedVariables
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
                app.Logger.LogError("Template preview failed ({ExceptionType}).", exception.GetType().Name);
                return Results.Problem("The template preview could not be rendered locally.", statusCode: 422);
            }
        });

        app.MapPost("/api/templates/batch", (TemplateBatchRequest request, CancellationToken cancellationToken) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                return Results.Ok(ZplTemplateBatchRenderer.Render(request.Template, request.Rows, cancellationToken));
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

        app.MapPost("/api/verification/labelary", async (
            RenderRequest request,
            IHttpClientFactory clients,
            CancellationToken cancellationToken,
            int labelIndex = 0) =>
        {
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
            try
            {
                var result = await LabelaryVerifier.VerifyAsync(
                    clients.CreateClient("Labelary"), request, cancellationToken, labelIndex);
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
    }
}
