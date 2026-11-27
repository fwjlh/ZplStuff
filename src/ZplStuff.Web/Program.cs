using ZplStuff.Core;
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health", () => Results.Ok(new { status = "ok", application = "ZplStuff" }));
app.MapPost("/api/preview/inspect", (PreviewRequest request) => Results.Ok(ZplInspector.Inspect(request.Zpl)));
app.Run();
public sealed record PreviewRequest(string Zpl);