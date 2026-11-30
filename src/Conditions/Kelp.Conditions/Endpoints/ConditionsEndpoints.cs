using Kelp.Conditions.Lookup;

namespace Kelp.Conditions.Endpoints;

public static class ConditionsEndpoints
{
    extension(WebApplication app)
    {
        public void MapConditionsEndpoints()
        {
            // A system endpoint: Trips and Catches call it over Dapr service invocation, with no Angler, and the
            // gateway has no route to it. So there is deliberately no RequireAuthorization.
            app.MapGet("/api/conditions", async (ConditionsLookup lookup, double latitude, double longitude,
                DateTimeOffset recordedAt, CancellationToken ct) =>
            {
                // An error status rather than empty Conditions, so the caller's resiliency policy and RETRY take over.
                // TODO(#18): register ConditionsUnavailableException → 503 with AddKelpProblemDetails once it exists.
                try
                {
                    var conditions = await lookup.LookupAsync(latitude, longitude, recordedAt, ct);
                    return Results.Ok(conditions);
                }
                catch (ConditionsUnavailableException ex)
                {
                    return Results.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
                }
            });
        }
    }
}
