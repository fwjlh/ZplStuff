using ZplStuff.Web.Rendering;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health", () => Results.Ok(new { status = "ok", application = "ZplStuff" }));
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
        app.Logger.LogError(exception, "Local ZPL rendering failed.");
        return Results.Problem("The local renderer could not process this label.", statusCode: 422);
    }
});

app.Run();

public sealed record RenderRequest(string Zpl, double WidthInches, double HeightInches, int Dpi);
