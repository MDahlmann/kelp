using Refit;

namespace Kelp.Conditions.RefitInterfaces;

/// <summary>
/// The Open-Meteo forecast API. Asks only for the hourly values Conditions needs, with wind in m/s and every time in
/// GMT, so the returned times are UTC.
/// </summary>
public interface IOpenMeteoForecastApi
{
    /// <summary>
    /// Gets the hourly forecast slots from <paramref name="startHour"/> to <paramref name="endHour"/> (both UTC,
    /// whole hours, inclusive) at the given location.
    /// </summary>
    [Get("/v1/forecast?hourly=temperature_2m,wind_speed_10m,wind_direction_10m,weather_code&wind_speed_unit=ms&timezone=GMT")]
    Task<OpenMeteoForecastDTO> GetHourlyForecastAsync(
        double latitude,
        double longitude,
        [AliasAs("start_hour")][Query(Format = OpenMeteoForecastDTO.HourFormat)] DateTime startHour,
        [AliasAs("end_hour")][Query(Format = OpenMeteoForecastDTO.HourFormat)] DateTime endHour,
        CancellationToken cancellationToken = default);
}
