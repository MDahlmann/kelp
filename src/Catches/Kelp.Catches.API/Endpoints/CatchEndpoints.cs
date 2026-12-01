using Kelp.Catches.Application;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.ServiceDefaults.Anglers;

namespace Kelp.Catches.API.Endpoints;

public static class CatchEndpoints
{
    extension(WebApplication app)
    {
        // Every route needs X-Angler-Id (UseCurrentAngler answers 401 without it), so none calls RequireAuthorization.
        public void MapCatchEndpoints()
        {
            app.MapPost("/api/catches", async (LogCatchRequest request, ICurrentAngler angler, ICommandDispatcher dispatcher) =>
            {
                var command = new LogCatchCommand(angler.Id, request.TripId, request.Species, request.LengthCm,
                    request.WeightKg, request.SpotName, request.Note, request.Location);
                var catchId = await dispatcher.DispatchAsync<LogCatchCommand, Guid>(command);
                return Results.Ok(catchId);
            });

            app.MapGet("/api/catches", async (Guid tripId, IQueryDispatcher dispatcher) =>
            {
                var catches = await dispatcher.DispatchAsync<GetCatchesQuery, List<CatchResponse>>(new GetCatchesQuery(tripId));
                return Results.Ok(catches);
            });

            app.MapGet("/api/species", async (IQueryDispatcher dispatcher) =>
            {
                var species = await dispatcher.DispatchAsync<GetSpeciesQuery, List<SpeciesResponse>>(new GetSpeciesQuery());
                return Results.Ok(species);
            });
        }
    }
}
