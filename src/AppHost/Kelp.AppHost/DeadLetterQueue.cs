using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace Kelp.AppHost;

/// <summary>
/// Declares the `conditions-dead-letter` queue through the RabbitMQ management HTTP API. Dapr only creates a queue for
/// a subscribing app, and nothing may subscribe to the dead-letter topic (a subscriber would acknowledge and empty it),
/// so without this RabbitMQ drops every dead-lettered message.
/// </summary>
public static class DeadLetterQueue
{
    // The topic the Trips, Catches and Feed subscriptions dead-letter to (each has its own `ConditionsDeadLetterTopic`).
    private const string Name = "conditions-dead-letter";

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);
    private const int MaxAttempts = 30;

    /// <summary>
    /// Declares the exchange, the queue and the binding between them. Every call is idempotent, so it runs on every
    /// start. The exchange matches what Dapr declares for a topic (fanout, durable, not auto-deleted; see
    /// `dapr/components/pubsub.yaml`), otherwise Dapr's own declaration fails with PRECONDITION_FAILED.
    /// </summary>
    public static async Task DeclareAsync(Uri managementUrl, string username, string password, CancellationToken ct)
    {
        // A plain HttpClient rather than Refit: three calls to broker setup the AppHost owns, not an API a service calls.
        using var http = new HttpClient { BaseAddress = managementUrl };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}")));

        // The default vhost "/" is %2F in the management API's paths.
        await SendAsync(http, HttpMethod.Put, $"api/exchanges/%2F/{Name}",
            new { type = "fanout", durable = true, auto_delete = false, @internal = false, arguments = new { } }, ct);
        await SendAsync(http, HttpMethod.Put, $"api/queues/%2F/{Name}",
            new { durable = true, auto_delete = false, arguments = new { } }, ct);
        await SendAsync(http, HttpMethod.Post, $"api/bindings/%2F/e/{Name}/q/{Name}",
            new { routing_key = "", arguments = new { } }, ct);
    }

    // RabbitMQ reports healthy once AMQP accepts connections; the management plugin can start a moment later.
    private static async Task SendAsync(HttpClient http, HttpMethod method, string path, object body, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            HttpResponseMessage response;
            try
            {
                using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
                response = await http.SendAsync(request, ct);
            }
            catch (HttpRequestException) when (attempt < MaxAttempts)
            {
                await Task.Delay(RetryDelay, ct);
                continue;
            }

            using (response)
            {
                if (response.StatusCode != HttpStatusCode.ServiceUnavailable || attempt == MaxAttempts)
                {
                    response.EnsureSuccessStatusCode();
                    return;
                }
            }

            await Task.Delay(RetryDelay, ct);
        }
    }
}
