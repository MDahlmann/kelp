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

    public static StringContent TripConditionsCaptured(Guid tripId)
        => Wrap("trip-conditions-captured", new
        {
            tripId,
            conditions = new
            {
                temperatureC = 11.4,
                windSpeedMs = 4.2,
                windDirectionDeg = 225,
                weatherCode = 3,
                observedAt = new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero)
            }
        });

    public static StringContent CatchConditionsCaptured(Guid catchId)
        => Wrap("catch-conditions-captured", new
        {
            catchId,
            conditions = new
            {
                temperatureC = 12.8,
                windSpeedMs = 3.6,
                windDirectionDeg = 240,
                weatherCode = 61,
                observedAt = new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero)
            }
        });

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
    }
}
