using System.Net;
using System.Text;

namespace Kelp.Client.Tests.Api;

/// <summary>
/// Stands in for the network: remembers the last request and its body, and answers <see cref="ResponseStatus"/>
/// (<c>200 OK</c> by default) with <see cref="ResponseJson"/> when it is set.
/// </summary>
public class RecordingHttpHandler : HttpMessageHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }
    public HttpStatusCode ResponseStatus { get; set; } = HttpStatusCode.OK;
    public string? ResponseJson { get; set; }
    public string ResponseContentType { get; set; } = "application/json";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastRequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

        // Like a real response, it points back at its request, which Refit reads when it builds an ApiException.
        var response = new HttpResponseMessage(ResponseStatus) { RequestMessage = request };
        if (ResponseJson is not null) response.Content = new StringContent(ResponseJson, Encoding.UTF8, ResponseContentType);
        return response;
    }
}
