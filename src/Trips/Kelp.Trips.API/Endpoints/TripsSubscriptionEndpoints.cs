using Dapr;
using Kelp.Trips.API.Events;
using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;

namespace Kelp.Trips.API.Endpoints;

public static class TripsSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string CatchLoggedTopic = "catch-logged";
    private const string TripStartedTopic = "trip-started";
    private const string ConditionsDeadLetterTopic = "conditions-dead-letter";

    extension(WebApplication app)
    {
        // Subscriptions are system endpoints (WithTopic marks them), so they need no X-Angler-Id. A redelivered event
        // is a no-op and still answers SUCCESS; any other failure becomes a 500, which Dapr retries.
        public void MapTripsSubscriptionEndpoints()
        {
            app.MapPost("/subscriptions/catch-logged", async (CatchLoggedEvent catchLogged, ICommandDispatcher dispatcher) =>
            {
                try
                {
                    await dispatcher.DispatchAsync(new CountCatchCommand(catchLogged.TripId, catchLogged.CatchId));
                }
                // A Trip Trips doesn't know (yet) is retried, within the inbound resiliency policy's bounds.
                catch (KeyNotFoundException)
                {
                    return Results.Ok(new { status = "RETRY" });
                }

                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, CatchLoggedTopic);

            // Trips' own trip-started, so the Conditions are captured after the start is committed rather than holding
            // up the Angler's request. It binds the record Trips publishes, which is already Trips' own copy.
            app.MapPost("/subscriptions/trip-started", async (TripStartedEvent tripStarted, ICommandDispatcher dispatcher) =>
            {
                try
                {
                    await dispatcher.DispatchAsync(new CaptureTripConditionsCommand(tripStarted.TripId));
                }
                // Conditions still failing after the invocation retries is retried within the inbound resiliency
                // policy's bounds, and then dead-lettered. The Trip stays without Conditions.
                catch (ConditionsUnavailableException)
                {
                    return Results.Ok(new { status = "RETRY" });
                }
                // The outbox commits the Trip with its trip-started, so this shouldn't happen; retried like catch-logged.
                catch (KeyNotFoundException)
                {
                    return Results.Ok(new { status = "RETRY" });
                }

                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(new TopicOptions
            {
                PubsubName = PubSubName,
                Name = TripStartedTopic,
                DeadLetterTopic = ConditionsDeadLetterTopic
            });
        }
    }
}
