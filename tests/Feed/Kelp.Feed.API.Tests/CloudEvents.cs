using System.Text;
using System.Text.Json;

namespace Kelp.Feed.API.Tests;

/// <summary>Builds events the way Dapr delivers them, and delivers them to Feed's subscriptions.</summary>
public static class CloudEvents
{
    // Dapr delivers the event wrapped in a CloudEvent envelope; UseCloudEvents unwraps its data for the endpoint.
    public static StringContent Wrap(string topic, object data)
    {
        var cloudEvent = new
        {
            specversion = "1.0",
            id = Guid.NewGuid().ToString(),
            source = "trips",
            type = "com.dapr.event.sent",
            topic,
            pubsubname = "pubsub",
            datacontenttype = "application/json",
            data
        };

        return new StringContent(JsonSerializer.Serialize(cloudEvent), Encoding.UTF8, "application/cloudevents+json");
    }

    public static StringContent TripStarted(Guid tripId, Guid anglerId, string? spotName, DateTimeOffset startedAt)
        => Wrap("trip-started", new { tripId, anglerId, spotName, startedAt });

    public static StringContent CatchLogged(
        Guid catchId,
        Guid tripId,
        Guid anglerId,
        string species,
        decimal? lengthCm,
        decimal? weightKg,
        string? spotName,
        DateTimeOffset loggedAt)
        => Wrap("catch-logged", new { catchId, tripId, anglerId, species, lengthCm, weightKg, spotName, loggedAt });

    public static StringContent TripFinished(Guid tripId, Guid anglerId, DateTimeOffset startedAt, DateTimeOffset finishedAt, int catchCount)
        => Wrap("trip-finished", new { tripId, anglerId, startedAt, finishedAt, catchCount });

    extension(HttpClient client)
    {
        /// <summary>Delivers a <c>trip-started</c> event to Feed's subscription and checks it was accepted.</summary>
        public async Task DeliverTripStartedAsync(Guid tripId, Guid anglerId, string? spotName, DateTimeOffset startedAt)
        {
            var content = TripStarted(tripId, anglerId, spotName, startedAt);
            var response = await client.PostAsync("/subscriptions/trip-started", content, TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }

        /// <summary>Delivers a <c>catch-logged</c> event to Feed's subscription and checks it was accepted.</summary>
        public async Task DeliverCatchLoggedAsync(Guid catchId, Guid tripId, Guid anglerId, string species, DateTimeOffset loggedAt)
        {
            var content = CatchLogged(catchId, tripId, anglerId, species, null, null, null, loggedAt);
            var response = await client.PostAsync("/subscriptions/catch-logged", content, TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }

        /// <summary>Delivers a <c>trip-finished</c> event to Feed's subscription and checks it was accepted.</summary>
        public async Task DeliverTripFinishedAsync(Guid tripId, Guid anglerId, DateTimeOffset startedAt, DateTimeOffset finishedAt, int catchCount)
        {
            var content = TripFinished(tripId, anglerId, startedAt, finishedAt, catchCount);
            var response = await client.PostAsync("/subscriptions/trip-finished", content, TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }
    }
}
