using System.Text;
using System.Text.Json;

namespace Kelp.Trips.API.Tests;

/// <summary>Builds events the way Dapr delivers them, and delivers them to Trips' subscriptions.</summary>
public static class CloudEvents
{
    // Dapr delivers the event wrapped in a CloudEvent envelope; UseCloudEvents unwraps its data for the endpoint.
    public static StringContent Wrap(string topic, object data, string source = "catches")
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

    public static StringContent CatchLogged(Guid catchId, Guid tripId, Guid anglerId)
        => Wrap("catch-logged", new
        {
            catchId,
            tripId,
            anglerId,
            species = "Pike",
            lengthCm = 54.5m,
            weightKg = 1.85m,
            spotName = "Reed bed",
            loggedAt = new DateTimeOffset(2026, 6, 14, 6, 41, 18, TimeSpan.Zero)
        });

    public static StringContent TripStarted(Guid tripId, Guid anglerId, DateTimeOffset startedAt)
        => Wrap("trip-started", new
        {
            tripId,
            anglerId,
            spotName = "Old mill weir",
            startedAt
        }, source: "trips");

    extension(HttpClient client)
    {
        /// <summary>Delivers a <c>catch-logged</c> event to Trips' subscription and checks it was accepted.</summary>
        public async Task DeliverCatchLoggedAsync(Guid catchId, Guid tripId, Guid anglerId)
        {
            var response = await client.PostAsync("/subscriptions/catch-logged", CatchLogged(catchId, tripId, anglerId), TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }
    }
}
