using Dapr;
using Kelp.Feed.API.Events;
using Kelp.Feed.Application;
using Kelp.Feed.Application.FeedEntries;

namespace Kelp.Feed.API.Endpoints;

public static class FeedSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string TripStartedTopic = "trip-started";
    private const string CatchLoggedTopic = "catch-logged";
    private const string TripFinishedTopic = "trip-finished";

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

            app.MapPost("/subscriptions/catch-logged", async (CatchLoggedEvent catchLogged, ICommandDispatcher dispatcher) =>
            {
                var command = new RecordCatchLoggedCommand(
                    catchLogged.CatchId,
                    catchLogged.TripId,
                    catchLogged.AnglerId,
                    catchLogged.Species,
                    catchLogged.LengthCm,
                    catchLogged.WeightKg,
                    catchLogged.SpotName,
                    catchLogged.LoggedAt);
                await dispatcher.DispatchAsync(command);
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, CatchLoggedTopic);

            app.MapPost("/subscriptions/trip-finished", async (TripFinishedEvent tripFinished, ICommandDispatcher dispatcher) =>
            {
                var command = new RecordTripFinishedCommand(
                    tripFinished.TripId,
                    tripFinished.AnglerId,
                    tripFinished.StartedAt,
                    tripFinished.FinishedAt,
                    tripFinished.CatchCount);
                await dispatcher.DispatchAsync(command);
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, TripFinishedTopic);
        }
    }
}
