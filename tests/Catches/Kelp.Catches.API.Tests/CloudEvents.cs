using System.Text;
using System.Text.Json;

namespace Kelp.Catches.API.Tests;

/// <summary>Builds events the way Dapr delivers them, and delivers them to Catches' subscriptions.</summary>
public static class CloudEvents
{
    // Dapr delivers the event wrapped in a CloudEvent envelope; UseCloudEvents unwraps its data for the endpoint.
    public static StringContent Wrap(string topic, object data, string source = "trips")
    {
        var cloudEvent = new
        {
            specversion = "1.0",
            id = Guid.NewGuid().ToString(),
            source,
            type = "com.dapr.event.sent",
            topic,
            pubsubname = "pubsub",
            datacontenttype = "application/json",
            data
        };

        return new StringContent(JsonSerializer.Serialize(cloudEvent), Encoding.UTF8, "application/cloudevents+json");
    }

    public static StringContent TripStarted(Guid tripId, Guid anglerId)
        => Wrap("trip-started", new { tripId, anglerId, spotName = "Old mill weir", startedAt = new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero) });

    public static StringContent TripFinished(Guid tripId, Guid anglerId)
        => Wrap("trip-finished", new
        {
            tripId,
            anglerId,
            startedAt = new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero),
            finishedAt = new DateTimeOffset(2026, 6, 14, 9, 47, 5, TimeSpan.Zero),
            catchCount = 3
        });

    /// <summary>Catches' own <c>catch-logged</c>, as it comes back to its capture subscription.</summary>
    public static StringContent CatchLogged(Guid catchId, Guid tripId, Guid anglerId, DateTimeOffset loggedAt)
        => Wrap("catch-logged", new
        {
            catchId,
            tripId,
            anglerId,
            species = "Pike",
            lengthCm = (decimal?)null,
            weightKg = (decimal?)null,
            spotName = (string?)null,
            loggedAt
        }, source: "catches");

    extension(HttpClient client)
    {
        /// <summary>Delivers a <c>trip-started</c> event to Catches' subscription and checks it was accepted.</summary>
        public async Task DeliverTripStartedAsync(Guid tripId, Guid anglerId)
        {
            var response = await client.PostAsync("/subscriptions/trip-started", TripStarted(tripId, anglerId), TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }

        /// <summary>Delivers a <c>trip-finished</c> event to Catches' subscription and checks it was accepted.</summary>
        public async Task DeliverTripFinishedAsync(Guid tripId, Guid anglerId)
        {
            var response = await client.PostAsync("/subscriptions/trip-finished", TripFinished(tripId, anglerId), TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }
    }
}
