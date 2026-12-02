using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace BaosatPdf;

public sealed class GotenbergGateway(HttpClient client, string? baseUrl, string? username, string? password)
    : IPdfGateway, IDisposable
{
    public void Dispose() => client.Dispose();

    public async Task ExecuteAsync(string route, HttpMethod method, HttpContent? content,
        IReadOnlyDictionary<string, string[]> headers, Func<HttpResponseMessage, CancellationToken, Task> consume,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(baseUrl?.TrimEnd('/') + "/", UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme is not ("http" or "https") || endpoint.UserInfo.Length != 0 ||
            endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0)
            throw new PdfGatewayConfigurationException();

        using var request = new HttpRequestMessage(method, new Uri(endpoint, route)) { Content = content };
        if (!string.IsNullOrEmpty(username))
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}")));

        foreach (var (name, value) in headers)
            request.Headers.TryAddWithoutValidation(name, value);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(120));
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        if ((int)response.StatusCode is >= 300 and < 400 || response.StatusCode == HttpStatusCode.Unauthorized)
            throw new HttpRequestException("Gotenberg rejected the connection.");

        await consume(response, deadline.Token);
    }
}
