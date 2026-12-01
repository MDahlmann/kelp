using Kelp.Bff.TripDetail;

namespace Kelp.Bff.Endpoints;

public static class ViewEndpoints
{
    extension(WebApplication app)
    {
        // Every route needs X-Angler-Id (UseCurrentAngler answers 401 without it), so none calls RequireAuthorization.
        public void MapViewEndpoints()
        {
            app.MapGet("/api/views/trip-detail/{tripId:guid}", async (Guid tripId, TripDetailComposer composer, CancellationToken ct) =>
                await composer.ComposeAsync(tripId, ct));
        }
    }
}
