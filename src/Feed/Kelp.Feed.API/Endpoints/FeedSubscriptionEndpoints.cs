using Dapr;
using Kelp.Feed.API.Events;

namespace Kelp.Feed.API.Endpoints;

public static class FeedSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string TripStartedTopic = "trip-started";

    extension(WebApplication app)
    {
        // Walking-skeleton subscription: it only logs. The Trip-started-in-the-Feed slice replaces the handler.
        public void MapFeedSubscriptionEndpoints()
        {
            app.MapPost("/subscriptions/trip-started", (
                TripStartedEvent tripStarted,
                ILogger<Program> logger) =>
            {
                logger.LogInformation("trip-started {TripId} received, started at {StartedAt}", tripStarted.TripId, tripStarted.StartedAt);
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, TripStartedTopic);
        }
    }
}
