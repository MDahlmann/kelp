using System.Net;

namespace Kelp.Catches.API.Tests.Catches;

/// <summary>
/// Stands in for the Dapr sidecar under the Conditions Refit client: it records each request as it is sent and answers
/// with <see cref="Answer"/>.
/// </summary>
public class FakeConditionsHandler : HttpMessageHandler
{
    public List<Uri> Requests { get; } = [];

    public Func<HttpResponseMessage> Answer { get; set; } = () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        // A real answer points back at its request, and Refit reads it from there when it builds an ApiException.
        var answer = Answer();
        answer.RequestMessage = request;
        return Task.FromResult(answer);
    }
}
