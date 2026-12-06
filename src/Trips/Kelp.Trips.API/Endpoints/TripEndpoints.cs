using Kelp.ServiceDefaults.Anglers;
using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Trips.API.Endpoints;

public static class TripEndpoints
{
    extension(WebApplication app)
    {
        // Every route needs X-Angler-Id (UseCurrentAngler answers 401 without it), so none calls RequireAuthorization.
        public void MapTripEndpoints()
        {
            app.MapPost("/api/trips", async (StartTripRequest request, ICurrentAngler angler, ICommandDispatcher dispatcher) =>
            {
                var command = new StartTripCommand(angler.Id, request.SpotName, request.Location);
                var tripId = await dispatcher.DispatchAsync<StartTripCommand, Guid>(command);
                return Results.Ok(tripId);
            });

            app.MapPost("/api/trips/{id:guid}/finish", async (Guid id, ICurrentAngler angler, ICommandDispatcher dispatcher) =>
            {
                await dispatcher.DispatchAsync(new FinishTripCommand(id, angler.Id));
                return Results.NoContent();
            });

            app.MapGet("/api/trips", async (Guid anglerId, IQueryDispatcher dispatcher) =>
            {
                var trips = await dispatcher.DispatchAsync<GetAnglerTripsQuery, List<TripResponse>>(new GetAnglerTripsQuery(anglerId));
                return Results.Ok(trips);
            });

            app.MapGet("/api/trips/active", async (IQueryDispatcher dispatcher) =>
            {
                var activeTrips = await dispatcher.DispatchAsync<GetActiveTripsQuery, List<ActiveTripResponse>>(new GetActiveTripsQuery());
                return Results.Ok(activeTrips);
            });

            app.MapGet("/api/trips/{id:guid}", async (Guid id, IQueryDispatcher dispatcher) =>
            {
                var trip = await dispatcher.DispatchAsync<GetTripQuery, TripResponse>(new GetTripQuery(id));
                return Results.Ok(trip);
            });
        }
    }
}
