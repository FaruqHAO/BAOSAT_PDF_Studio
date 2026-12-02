using System.Net.Http.Headers;

namespace BaosatPdf;

public sealed class PdfEngine(IPdfGateway gateway)
{
    private static readonly string[] RequestHeaders =
    [
        "Gotenberg-Output-Filename", "Gotenberg-Trace", "Gotenberg-Webhook-Url",
        "Gotenberg-Webhook-Method", "Gotenberg-Webhook-Events-Url",
        "Gotenberg-Webhook-Error-Url", "Gotenberg-Webhook-Error-Method",
        "Gotenberg-Webhook-Extra-Http-Headers", "traceparent", "baggage"
    ];

    public async Task SendAsync(HttpContext context, HttpMethod method, string route,
        HttpContent? body = null, bool demo = false)
    {
        var headers = new Dictionary<string, string[]>();
        if (demo)
            headers["Gotenberg-Output-Filename"] = ["baosat-sample-invoice"];
        else if (method == HttpMethod.Post)
            foreach (var name in RequestHeaders)
                if (context.Request.Headers.TryGetValue(name, out var values))
                    headers[name] = values.Select(value => value ?? string.Empty).ToArray();

        try
        {
            await gateway.ExecuteAsync(route, method, body, headers,
                (response, token) => WriteResponseAsync(context, response, token), context.RequestAborted);
        }
        catch (PdfGatewayConfigurationException)
        {
            await FailureAsync(context, 503, "Configure the Gotenberg base URL.");
        }
        catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
        {
            if (context.Response.HasStarted) context.Abort();
            else await FailureAsync(context, 504, "Gotenberg did not complete within the request deadline.");
        }
        catch (HttpRequestException)
        {
            if (context.Response.HasStarted) context.Abort();
            else await FailureAsync(context, 502, "Could not complete the request to Gotenberg.");
        }
        catch (BadHttpRequestException exception)
        {
            if (context.Response.HasStarted) context.Abort();
            else await FailureAsync(context, exception.StatusCode, "The upload could not be accepted.");
        }
    }

    private static async Task WriteResponseAsync(HttpContext context, HttpResponseMessage response,
        CancellationToken token)
    {
        context.Response.StatusCode = (int)response.StatusCode;
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var textual = mediaType is "application/json" or "application/problem+json" or "text/plain" or "text/markdown";
        context.Response.ContentType = textual || mediaType is "application/pdf" or "application/zip" or "image/png" or "image/jpeg" or "image/webp"
            ? response.Content.Headers.ContentType!.ToString() : "application/octet-stream";

        var disposition = response.Content.Headers.ContentDisposition;
        if (response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.NoContent &&
            (!textual || disposition is not null))
        {
            var name = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"');
            name = Path.GetFileName(name?.Replace('\\', '/'));
            context.Response.Headers.ContentDisposition =
                new ContentDispositionHeaderValue("attachment") { FileNameStar = string.IsNullOrWhiteSpace(name) ? "result" : name }.ToString();
        }

        foreach (var header in response.Headers)
            if (header.Key.StartsWith("Gotenberg-", StringComparison.OrdinalIgnoreCase))
                context.Response.Headers[header.Key] = header.Value.ToArray();

        if (response.StatusCode != System.Net.HttpStatusCode.NoContent)
            await response.Content.CopyToAsync(context.Response.Body, token);
    }

    private static Task FailureAsync(HttpContext context, int status, string message)
    {
        context.Response.Clear();
        context.Response.Headers.CacheControl = "no-store";
        return Results.Problem(message, statusCode: status).ExecuteAsync(context);
    }

    public const string SampleInvoice = """
        <!doctype html><html lang="en"><meta charset="utf-8"><title>BAOSAT sample invoice</title>
        <style>
        body { font: 16px sans-serif; color: #1c2442; margin: 50px; }
        h1 { font-size: 50px; margin-bottom: 10px; } p { color: #555d70; }
        table { width: 100%; border-collapse: collapse; margin-top: 45px; }
        th, td { border-bottom: 1px solid #ccd1de; padding: 14px; text-align: left; }
        </style>
        <p>BAOSAT TECHNOLOGY &amp; SERVICES</p><h1>Invoice</h1>
        <p>INV-DEMO-001 · Sample for BAOSAT PDF Studio</p>
        <table><thead><tr><th>Description</th><th>Qty</th><th>Amount</th></tr></thead>
        <tbody><tr><td>Application integration</td><td>1</td><td>QAR 500.00</td></tr>
        <tr><td>Documentation</td><td>1</td><td>QAR 150.00</td></tr>
        <tr><th colspan="2">Total</th><th>QAR 650.00</th></tr></tbody></table></html>
        """;
}
