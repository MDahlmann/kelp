using Kelp.Trips.Application.Trips;
using Kelp.Trips.Domain.Trips;
using Kelp.Trips.Infrastructure.RefitInterfaces;

namespace Kelp.Trips.Infrastructure.Trips;

public class ConditionsLookup : IConditionsLookup
{
    private readonly IConditionsApi _conditionsApi;

    public ConditionsLookup(IConditionsApi conditionsApi)
    {
        _conditionsApi = conditionsApi;
    }

    public async Task<Conditions> LookupAsync(Location location, DateTimeOffset recordedAt)
    {
        ConditionsDTO conditions;
        try
        {
            conditions = await _conditionsApi.GetConditionsAsync(location.Latitude, location.Longitude, recordedAt);
        }
        // Any answer but a success, or none at all (the sidecar or Conditions down, the invocation policy's timeout,
        // a body that won't deserialise), means no Conditions this time. Command handlers take no cancellation token,
        // so a cancellation here can only be a timeout.
        catch (Exception ex)
        {
            throw new ConditionsUnavailableException("Conditions could not be reached, so none were captured.", ex);
        }

        return new Conditions(
            conditions.TemperatureC,
            conditions.WindSpeedMs,
            conditions.WindDirectionDeg,
            conditions.WeatherCode,
            conditions.ObservedAt);
    }
}
