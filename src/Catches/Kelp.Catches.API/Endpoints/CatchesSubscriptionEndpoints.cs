using Dapr;
using Kelp.Catches.API.Events;
using Kelp.Catches.Application;
using Kelp.Catches.Application.KnownTrips;

namespace Kelp.Catches.API.Endpoints;

public static class CatchesSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string TripStartedTopic = "trip-started";
    private const string TripFinishedTopic = "trip-finished";

    extension(WebApplication app)
    {
        // Subscriptions are system endpoints (WithTopic marks them), so they need no X-Angler-Id. A redelivered event
        // is a no-op and still answers SUCCESS; any other failure becomes a 500, which Dapr retries.
        public void MapCatchesSubscriptionEndpoints()
        {
            app.MapPost("/subscriptions/trip-started", async (TripStartedEvent tripStarted, ICommandDispatcher dispatcher) =>
            {
                await dispatcher.DispatchAsync(new RecordTripStartedCommand(tripStarted.TripId, tripStarted.AnglerId));
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, TripStartedTopic);

            app.MapPost("/subscriptions/trip-finished", async (TripFinishedEvent tripFinished, ICommandDispatcher dispatcher) =>
            {
                await dispatcher.DispatchAsync(new RecordTripFinishedCommand(tripFinished.TripId, tripFinished.AnglerId));
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, TripFinishedTopic);
        }
    }
}
