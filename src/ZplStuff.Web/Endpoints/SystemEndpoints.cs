using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace ZplStuff.Web.Endpoints;

public static class SystemEndpoints
{
    public static void MapSystemEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok", application = "ZplStuff" }));
    }
}
