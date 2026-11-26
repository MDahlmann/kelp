using Dapr.Client;
using Kelp.Trips.API.Events;

namespace Kelp.Trips.API.Endpoints;

public static class TripEndpoints
{
    private const string PubSubName = "pubsub";
    private const string TripStartedTopic = "trip-started";

    extension(WebApplication app)
    {
        // Walking-skeleton stub: no Trip is stored yet and the event is published straight through DaprClient,
        // without the outbox, and AnglerId is Guid.Empty until the X-Angler-Id middleware exists. The Start Trip slice
        // replaces this with the command, repository and outbox.
        public void MapTripEndpoints()
        {
            app.MapPost("/api/trips", async (
                StartTripRequest request,
                DaprClient daprClient,
                TimeProvider timeProvider,
                CancellationToken ct) =>
            {
                var tripStarted = new TripStartedEvent(
                    Guid.NewGuid(),
                    Guid.Empty,
                    request.SpotName,
                    timeProvider.GetUtcNow());

                await daprClient.PublishEventAsync(PubSubName, TripStartedTopic, tripStarted, ct);

                return Results.Ok(tripStarted.TripId);
            });
        }
    }
}

public record StartTripRequest(string? SpotName);
