namespace BaosatPdf;

public interface IPdfGateway
{
    Task ExecuteAsync(string route, HttpMethod method, HttpContent? content,
        IReadOnlyDictionary<string, string[]> headers,
        Func<HttpResponseMessage, CancellationToken, Task> consume,
        CancellationToken cancellationToken);
}

public sealed class PdfGatewayConfigurationException : Exception { }
