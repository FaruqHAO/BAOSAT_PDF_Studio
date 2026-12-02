using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.RateLimiting;
using BaosatPdf;

const int uploadLimit = 25 * 1024 * 1024;
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseStaticWebAssets();
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = uploadLimit);
builder.Services.AddHttpClient("Gotenberg", client => client.Timeout = Timeout.InfiniteTimeSpan)
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    });
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("public", limiter =>
    {
        limiter.PermitLimit = 12;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
    options.AddConcurrencyLimiter("workspace", limiter =>
    {
        limiter.PermitLimit = 3;
        limiter.QueueLimit = 0;
    });
});

builder.Services.AddScoped<IPdfGateway>(services =>
{
    var config = services.GetRequiredService<IConfiguration>();
    return new GotenbergGateway(services.GetRequiredService<IHttpClientFactory>().CreateClient("Gotenberg"),
        config["Gotenberg:BaseUrl"], config["Gotenberg:Username"], config["Gotenberg:Password"]);
});
builder.Services.AddScoped<PdfEngine>();

var app = builder.Build();
var accessKey = app.Configuration["Workspace:ApiKey"];
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    if (context.Request.Path.StartsWithSegments("/api"))
        context.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "BAOSAT PDF Studio v1");
    options.DocumentTitle = "BAOSAT PDF Studio API";
});
app.MapGet("/openapi/v1.json", () => Results.Json(StudioOpenApi.Create()));
app.MapFallbackToFile("index.html");

app.MapGet("/api/operations", () => Operations.All);
app.MapGet("/api/health", (HttpContext context, PdfEngine engine) =>
    engine.SendAsync(context, HttpMethod.Get, "health")).RequireRateLimiting("public");
app.MapPost("/api/demo", async (HttpContext context, PdfEngine engine) =>
{
    using var form = new MultipartFormDataContent();
    form.Add(new StringContent(PdfEngine.SampleInvoice, Encoding.UTF8, "text/html"), "files", "index.html");
    await engine.SendAsync(context, HttpMethod.Post, "forms/chromium/convert/html", form, demo: true);
}).RequireRateLimiting("public");

var workspace = app.MapGroup("/api/workspace").RequireRateLimiting("workspace");
workspace.AddEndpointFilter(async (context, next) =>
{
    var headers = context.HttpContext.Request.Headers;
    if (string.IsNullOrWhiteSpace(accessKey))
        return Results.Problem("The full workspace has no API key configured.", statusCode: 503);
    if (!headers.TryGetValue("X-Api-Key", out var supplied) || supplied.Count != 1 ||
        !CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(accessKey)),
            SHA256.HashData(Encoding.UTF8.GetBytes(supplied.ToString()))))
        return Results.Problem("Provide a valid workspace key in X-Api-Key.", statusCode: 401);
    return await next(context);
});
workspace.MapGet("/engine/{operation}", (HttpContext context, string operation, PdfEngine engine) =>
    operation is "version" or "debug"
        ? engine.SendAsync(context, HttpMethod.Get, operation)
        : Results.NotFound().ExecuteAsync(context));
workspace.MapPost("/operations/{operation}", async (HttpContext context, string operation, PdfEngine engine) =>
{
    if (!Operations.ById.TryGetValue(operation, out var definition))
    {
        await Results.NotFound().ExecuteAsync(context);
        return;
    }
    if (!MediaTypeHeaderValue.TryParse(context.Request.ContentType, out var contentType) ||
        !string.Equals(contentType.MediaType, "multipart/form-data", StringComparison.OrdinalIgnoreCase) ||
        !contentType.Parameters.Any(parameter => parameter.Name.Equals("boundary", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(parameter.Value?.Trim('"'))))
    {
        await Results.Problem("Send multipart/form-data with a boundary.", statusCode: 415).ExecuteAsync(context);
        return;
    }
    using var body = new StreamContent(context.Request.Body);
    body.Headers.ContentType = contentType;
    if (context.Request.ContentLength is long length)
        body.Headers.ContentLength = length;
    await engine.SendAsync(context, HttpMethod.Post, definition.Route, body);
});
app.Run();
