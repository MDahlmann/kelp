using System.Net;

namespace Kelp.Client.Tests.Api;

/// <summary>Stands in for the network: remembers the last request and answers <c>200 OK</c>.</summary>
public class RecordingHttpHandler : HttpMessageHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }
}
