using Dapr;
using Kelp.Feed.API.Events;

namespace Kelp.Feed.API.Endpoints;

public static class FeedSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string TripStartedTopic = "trip-started";
    private const string DeadLetterTopic = "conditions-dead-letter";
    private const string FailTripStartedKey = "Skeleton:FailTripStarted";

    extension(WebApplication app)
    {
        // Walking-skeleton subscriptions: they only log. FailTripStartedKey makes trip-started answer RETRY so the
        // pubsub inbound resiliency policy and the dead-letter topic can be seen. The Trip-started-in-the-Feed slice
        // replaces the handler. The scaffold slice removes the flag, the dead-letter topic on trip-started and the
        // dead-letter subscription: in the real design only Conditions-related subscriptions dead-letter.
        public void MapFeedSubscriptionEndpoints()
        {
            app.MapPost("/subscriptions/trip-started", (
                TripStartedEvent tripStarted,
                IConfiguration configuration,
                ILogger<Program> logger) =>
            {
                if (configuration.GetValue<bool>(FailTripStartedKey))
                {
                    logger.LogWarning("trip-started {TripId} answered RETRY because {Flag} is on", tripStarted.TripId, FailTripStartedKey);
                    return Results.Ok(new { status = "RETRY" });
                }

                logger.LogInformation("trip-started {TripId} received, started at {StartedAt}", tripStarted.TripId, tripStarted.StartedAt);
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(new TopicOptions
            {
                PubsubName = PubSubName,
                Name = TripStartedTopic,
                DeadLetterTopic = DeadLetterTopic
            });

            app.MapPost("/subscriptions/conditions-dead-letter", (
                TripStartedEvent deadLettered,
                ILogger<Program> logger) =>
            {
                logger.LogWarning("{TripId} landed on {Topic}", deadLettered.TripId, DeadLetterTopic);
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, DeadLetterTopic);
        }
    }
}
