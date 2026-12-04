using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace ZplStuff.Web.Security;

public static class ApiRequestRateLimiting
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
    private const int GeneralLimit = 120;
    private const int ExpensiveLimit = 20;
    private const int SensitiveOperationLimit = 3;
    private const int PrinterProbeLimit = 10;
    private const int BarcodeProofreadLimit = 10;
    private const int ProfileMutationLimit = 20;
    private const int DatabaseTestLimit = 5;
    private const int TemplateWriteLimit = 30;
    private const int ClientBucketCount = 256;

    public static IServiceCollection AddZplStuffRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                context.HttpContext.Response.Headers["Retry-After"] = "60";
                return ValueTask.CompletedTask;
            };
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(CreatePartition);
        });
        return services;
    }

    private static RateLimitPartition<string> CreatePartition(HttpContext context)
    {
        var path = context.Request.Path;
        if (!path.StartsWithSegments("/api"))
            return RateLimitPartition.GetNoLimiter("non-api");

        var client = GetClientKey(context.Connection.RemoteIpAddress);
        var (category, limit) = GetPolicy(path);
        return RateLimitPartition.GetFixedWindowLimiter(
            $"{client}:{category}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = Window,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    }

    internal static string GetClientKey(IPAddress? address)
    {
        if (address is null)
            return "unknown";

        var normalized = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        var hash = 2166136261u;
        foreach (var value in normalized.GetAddressBytes())
            hash = (hash ^ value) * 16777619u;

        return "bucket-" + (hash % ClientBucketCount);
    }

    private static (string Category, int Limit) GetPolicy(PathString path)
    {
        if (path.StartsWithSegments("/api/printers/test-print"))
            return ("printer-send", SensitiveOperationLimit);

        if (path.StartsWithSegments("/api/data/profiles/unlock"))
            return ("vault-unlock", SensitiveOperationLimit);

        if (IsPrinterProbe(path))
            return ("printer-probe", PrinterProbeLimit);

        if (path.StartsWithSegments("/api/preview/proofread"))
            return ("barcode-proofread", BarcodeProofreadLimit);

        if (path.StartsWithSegments("/api/data/profiles/test"))
            return ("database-test", DatabaseTestLimit);

        if (IsExpensiveOperation(path))
            return ("resource-intensive", ExpensiveLimit);

        if (IsProfileMutation(path))
            return ("profile-mutation", ProfileMutationLimit);

        if (IsTemplateWrite(path))
            return ("template-write", TemplateWriteLimit);

        return ("general", GeneralLimit);
    }

    private static bool IsPrinterProbe(PathString path) =>
        path.StartsWithSegments("/api/printers/test-connection")
        || path.StartsWithSegments("/api/printers/identify-zebra")
        || path.StartsWithSegments("/api/printers/inspect-zebra");

    private static bool IsProfileMutation(PathString path) =>
        path.StartsWithSegments("/api/printers/profiles")
        || path.StartsWithSegments("/api/data/profiles");

    private static bool IsTemplateWrite(PathString path) =>
        path.StartsWithSegments("/api/templates");

    private static bool IsExpensiveOperation(PathString path) =>
        path.StartsWithSegments("/api/preview/render")
        || path.StartsWithSegments("/api/templates/variables")
        || path.StartsWithSegments("/api/templates/validate")
        || path.StartsWithSegments("/api/templates/preview")
        || path.StartsWithSegments("/api/templates/batch")
        || path.StartsWithSegments("/api/templates/from-database")
        || path.StartsWithSegments("/api/verification/labelary")
        || path.StartsWithSegments("/api/data/query")
        || path.StartsWithSegments("/api/data/excel");
}
