using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Kelp.Feed.Contracts.Models.FeedModels;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Feed.API.Tests;

/// <summary>Builds events the way Dapr delivers them, and reads the Feed back, for the API tests.</summary>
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

    extension(HttpClient client)
    {
        /// <summary>Delivers a <c>trip-started</c> event to Feed's subscription and checks it was accepted.</summary>
        public async Task DeliverTripStartedAsync(Guid tripId, Guid anglerId, string? spotName, DateTimeOffset startedAt)
        {
            var content = TripStarted(tripId, anglerId, spotName, startedAt);
            var response = await client.PostAsync("/subscriptions/trip-started", content, TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }

        /// <summary>Reads a <c>GET /api/feed</c> with kelp's JSON settings, so Kind reads as a string.</summary>
        public async Task<List<FeedEntryResponse>> GetFeedAsync(string url = "/api/feed")
            => await client.GetFromJsonAsync<List<FeedEntryResponse>>(url, KelpJson.SerializerOptions, TestContext.Current.CancellationToken) ?? [];
    }
}
