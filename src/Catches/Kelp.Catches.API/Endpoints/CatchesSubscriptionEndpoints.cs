using Dapr;
using Kelp.Catches.API.Events;
using Kelp.Catches.Application;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Application.KnownTrips;

namespace Kelp.Catches.API.Endpoints;

public static class CatchesSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string TripStartedTopic = "trip-started";
    private const string TripFinishedTopic = "trip-finished";
    private const string CatchLoggedTopic = "catch-logged";
    private const string ConditionsDeadLetterTopic = "conditions-dead-letter";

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

            // Catches' own catch-logged, so the Conditions are captured after the Catch is committed rather than holding
            // up the Angler's request. It binds the record Catches publishes, which is already Catches' own copy.
            app.MapPost("/subscriptions/catch-logged", async (CatchLoggedEvent catchLogged, ICommandDispatcher dispatcher) =>
            {
                try
                {
                    await dispatcher.DispatchAsync(new CaptureCatchConditionsCommand(catchLogged.CatchId));
                }
                // Conditions still failing after the invocation retries is retried within the inbound resiliency
                // policy's bounds, and then dead-lettered. The Catch stays without Conditions.
                catch (ConditionsUnavailableException)
                {
                    return Results.Ok(new { status = "RETRY" });
                }
                // The outbox commits the Catch with its catch-logged, so this shouldn't happen; retried all the same.
                catch (KeyNotFoundException)
                {
                    return Results.Ok(new { status = "RETRY" });
                }

                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(new TopicOptions
            {
                PubsubName = PubSubName,
                Name = CatchLoggedTopic,
                DeadLetterTopic = ConditionsDeadLetterTopic
            });
        }
    }
}
