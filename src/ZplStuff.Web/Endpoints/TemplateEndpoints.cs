using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using ZplStuff.Web.Templates;

namespace ZplStuff.Web.Endpoints;

public static class TemplateEndpoints
{
    public static void MapTemplateEndpoints(this WebApplication app)
    {
        app.MapDelete("/api/templates/{id}", async (
            string id,
            TemplateDefinitionStore templates,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var deleted = await templates.DeleteAsync(id, cancellationToken);
                return deleted ? Results.Ok(new { deleted = true }) : Results.NotFound();
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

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
            if (request is null)
                return Results.BadRequest(new { error = "A request body is required." });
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
    }
}
