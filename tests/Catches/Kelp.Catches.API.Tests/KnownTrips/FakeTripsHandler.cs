using System.Net;

namespace Kelp.Catches.API.Tests.KnownTrips;

/// <summary>
/// Stands in for the Dapr sidecar under the Trips Refit client: it records each request as it is sent and answers
/// with <see cref="Answer"/>.
/// </summary>
public class FakeTripsHandler : HttpMessageHandler
{
    /// <summary>A request as it reached the sidecar. Dapr's handler puts the original URI back afterwards.</summary>
    public record SentRequest(HttpMethod Method, Uri Uri, string[] AnglerIds);

    public List<SentRequest> Requests { get; } = [];

    public Func<HttpResponseMessage> Answer { get; set; } = () => new HttpResponseMessage(HttpStatusCode.NotFound);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var anglerIds = request.Headers.TryGetValues("X-Angler-Id", out var values) ? values.ToArray() : [];
        Requests.Add(new SentRequest(request.Method, request.RequestUri!, anglerIds));
        // A real answer points back at its request, and Refit reads it from there when it builds an ApiException.
        var answer = Answer();
        answer.RequestMessage = request;
        return Task.FromResult(answer);
    }
}
