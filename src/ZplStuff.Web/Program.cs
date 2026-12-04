using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using ZplStuff.Web.Data;
using ZplStuff.Web.Endpoints;
using ZplStuff.Web.Excel;
using ZplStuff.Web.Printing;
using ZplStuff.Web.Proofreading;
using ZplStuff.Web.Security;
using ZplStuff.Web.Templates;

var builder = WebApplication.CreateBuilder(args);
LoopbackBindingValidator.Validate(builder.Configuration);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 12_000_000);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = 12_000_000);
builder.Services.AddHttpClient("Labelary", client => client.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false
    });
builder.Services.AddZplStuffRateLimiting();

var dataDirectory = builder.Configuration["ZplStuff:DataDirectory"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data");
builder.Services.AddSingleton<TemplateDefinitionStore>(_ => new TemplateDefinitionStore(dataDirectory));
builder.Services.AddSingleton<DatabaseProfileStore>(_ => new DatabaseProfileStore(dataDirectory));
builder.Services.AddSingleton<DatabaseQueryService>();
builder.Services.AddSingleton<ExcelWorkbookReader>();
builder.Services.AddSingleton<PrinterProfileStore>(_ => new PrinterProfileStore(dataDirectory));
builder.Services.AddSingleton<PrinterService>();

var app = builder.Build();
app.UseMiddleware<ZplStuff.Web.Security.ResponseSecurityHeadersMiddleware>();
app.UseMiddleware<ZplStuff.Web.Security.LoopbackOnlyMiddleware>();
app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapSystemEndpoints();
app.MapTemplateEndpoints();
app.MapDatabaseEndpoints();
app.MapPrinterEndpoints();
app.MapRenderingEndpoints();
app.MapBarcodeProofreadEndpoints();

app.Run();