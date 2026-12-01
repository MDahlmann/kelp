using Dapr;
using Kelp.Trips.API.Events;
using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;

namespace Kelp.Trips.API.Endpoints;

public static class TripsSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string CatchLoggedTopic = "catch-logged";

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
        }
    }
}
