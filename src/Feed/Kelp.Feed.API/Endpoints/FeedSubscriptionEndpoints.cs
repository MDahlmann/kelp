using Dapr;
using Kelp.Feed.API.Events;
using Kelp.Feed.Application;
using Kelp.Feed.Application.FeedEntries;

namespace Kelp.Feed.API.Endpoints;

public static class FeedSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string TripStartedTopic = "trip-started";

    extension(WebApplication app)
    {
        // Subscriptions are system endpoints (WithTopic marks them), so they need no X-Angler-Id. A redelivered event
        // is a no-op and still answers SUCCESS; any other failure becomes a 500, which Dapr retries.
        public void MapFeedSubscriptionEndpoints()
        {
            app.MapPost("/subscriptions/trip-started", async (TripStartedEvent tripStarted, ICommandDispatcher dispatcher) =>
            {
                var command = new RecordTripStartedCommand(tripStarted.TripId, tripStarted.AnglerId, tripStarted.SpotName, tripStarted.StartedAt);
                await dispatcher.DispatchAsync(command);
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, TripStartedTopic);
        }
    }
}
