using System.Net;
using System.Text;

namespace Kelp.Bff.Tests.RefitInterfaces;

/// <summary>
/// Stands in for the Dapr sidecar under the Trips and Catches Refit clients: it records each request as it is sent and
/// answers with the JSON in <see cref="Answers"/> for the app the request invokes.
/// </summary>
public class FakeSidecarHandler : HttpMessageHandler
{
    /// <summary>A request as it reached the sidecar. Dapr's handler puts the original URI back afterwards.</summary>
    public record SentRequest(Uri Uri, string[] AnglerIds);

    private readonly List<SentRequest> _requests = [];

    public IReadOnlyList<SentRequest> Requests
    {
        get
        {
            lock (_requests) return _requests.ToList();
        }
    }

    /// <summary>The JSON each Dapr app id answers with.</summary>
    public Dictionary<string, string> Answers { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri!;
        var anglerIds = request.Headers.TryGetValues("X-Angler-Id", out var values) ? values.ToArray() : [];
        lock (_requests) _requests.Add(new SentRequest(uri, anglerIds));

        var answer = Answers.FirstOrDefault(a => uri.AbsolutePath.Contains($"/invoke/{a.Key}/method/"));
        var response = answer.Value is null
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer.Value, Encoding.UTF8, "application/json") };
        // A real answer points back at its request, and Refit reads it from there when it builds an ApiException.
        response.RequestMessage = request;
        return Task.FromResult(response);
    }
}
