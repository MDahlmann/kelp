# Research: Weather API for Conditions

Question (issue #3): which free weather API should the Conditions service call for current weather by
latitude/longitude? Compared on API key, rate limits, fields, response shape, terms, and Refit fit
(`CODING_STANDARDS.md` section 7).

Researched 2026-11-24 against official docs plus one live request to each API (generic coordinates, no key).

## Recommendation

**Open-Meteo Forecast API** (`GET https://api.open-meteo.com/v1/forecast?...&current=...`).

- No API key, no account, no secret in config. Base URL is the only config value.
- One flat `current` object that holds every field we need, including wind gusts and both pressures.
- Course/demo use is explicitly allowed ("Use in educational content" is non-commercial).
- Limits (600/min, 10,000/day) are orders of magnitude above what a handful of Anglers will generate.

Runner-up: **MET Norway Locationforecast 2.0** (also keyless, CC BY 4.0) if Open-Meteo is unreachable. It needs
an identifying User-Agent, at most 4 decimal coordinates, and `Expires`-based caching, and it returns a forecast
time series rather than a "current" block. **OpenWeatherMap** is the weakest fit: it needs an account and an API
key (a secret to manage), and its precipitation fields are absent when no precipitation occurs.

## Comparison

| | Open-Meteo | MET Norway Locationforecast 2.0 | OpenWeatherMap Current Weather 2.5 |
|---|---|---|---|
| Endpoint | `https://api.open-meteo.com/v1/forecast` | `https://api.met.no/weatherapi/locationforecast/2.0/compact` (or `/complete`) | `https://api.openweathermap.org/data/2.5/weather` |
| API key | None for non-commercial use; `apikey` is "Only required to commercial use" [1] | None; identify via User-Agent [3] | Required (`appid`) [5] |
| Rate limits (free) | "Less than 10'000 API calls per day, 5'000 per hour and 600 per minute" [2] | "Keep total traffic below 20 requests per second"; 429 when throttled [3] | "60 API calls/minute, 1,000,000 calls/month" [4] |
| Other obligations | none | Identifying User-Agent; max 4 coordinate decimals (403 otherwise); don't repeat before `Expires`, use `If-Modified-Since` [3] | Account signup |
| Licence | CC BY 4.0 [2] | CC BY 4.0 [3] | ODbL [4] |
| Non-commercial / education OK | Yes, "Use in educational content" listed [2] | Yes (open data) | Yes (free tier) |
| Temperature | `temperature_2m` (°C) | `air_temperature` (°C) | `main.temp` (Kelvin unless `units=metric`) [5] |
| Wind speed / direction | `wind_speed_10m`, `wind_direction_10m` (km/h default; `wind_speed_unit=ms`) [1] | `wind_speed` (m/s), `wind_from_direction` | `wind.speed`, `wind.deg` [5] |
| Wind gusts | `wind_gusts_10m` | only in `/complete` (`wind_speed_of_gust`) | `wind.gust` |
| Pressure | `pressure_msl`, `surface_pressure` (hPa) | `air_pressure_at_sea_level` (hPa) | `main.pressure`, `main.sea_level`, `main.grnd_level` |
| Cloud cover | `cloud_cover` (%) | `cloud_area_fraction` (%) | `clouds.all` (%) |
| Precipitation | `precipitation` (mm, over `interval`) | `next_1_hours.details.precipitation_amount` (forecast) | `rain.1h` / `snow.1h`, **only present when it happened** [5] |
| Weather summary | `weather_code` (WMO code) | `symbol_code` string | `weather[0].id/main/description` |
| "Current" semantics | `current` block from 15-minutely model data (native in Central Europe/N. America, interpolated elsewhere) [1] | Pick the timeseries entry nearest now | Current conditions object |

Sources: [1] https://open-meteo.com/en/docs · [2] https://open-meteo.com/en/terms ·
[3] https://api.met.no/doc/TermsOfService · [4] https://openweathermap.org/price · [5] https://openweathermap.org/current .
MET Norway field names verified from a live `/compact` response.

## Open-Meteo response shape (verified live)

Request:

```
GET https://api.open-meteo.com/v1/forecast?latitude=55.68&longitude=12.57
    &current=temperature_2m,wind_speed_10m,wind_direction_10m,wind_gusts_10m,pressure_msl,surface_pressure,cloud_cover,precipitation,weather_code
    &wind_speed_unit=ms&timezone=GMT
```

Response:

```json
{
  "latitude": 55.6785, "longitude": 12.570435, "generationtime_ms": 0.096,
  "utc_offset_seconds": 0, "timezone": "GMT", "timezone_abbreviation": "GMT", "elevation": 17.0,
  "current_units": { "time": "iso8601", "interval": "seconds", "temperature_2m": "°C", "wind_speed_10m": "m/s",
    "wind_direction_10m": "°", "wind_gusts_10m": "m/s", "pressure_msl": "hPa", "surface_pressure": "hPa",
    "cloud_cover": "%", "precipitation": "mm", "weather_code": "wmo code" },
  "current": { "time": "2026-11-24T08:45", "interval": 900, "temperature_2m": 0.3, "wind_speed_10m": 2.40,
    "wind_direction_10m": 353, "wind_gusts_10m": 5.10, "pressure_msl": 1025.7, "surface_pressure": 1023.5,
    "cloud_cover": 86, "precipitation": 0.00, "weather_code": 3 }
}
```

Notes:
- Coordinates in the response are snapped to the model grid, so store the Angler's own lat/lon, not the echoed one.
- `current.time` is a local ISO string **without offset** (`2026-11-24T08:45`) in the zone given by `timezone`
  (default `GMT`). Keep `timezone=GMT` and parse as UTC; don't use `timezone=auto`.
- `current_units` is returned by the live API even though the docs page only documents `hourly_units`/`daily_units`.
- `interval` (seconds) is the window for backward-looking values such as `precipitation`.

## Refit notes (CODING_STANDARDS.md section 7)

- Interface: `RefitInterfaces/IOpenMeteoForecastApi.cs`, method `GetCurrentAsync(..., CancellationToken cancellationToken = default)`
  with the token last.
- Snake_case query names and JSON fields need explicit mapping: `[AliasAs("wind_speed_unit")]` on query params and
  `[JsonPropertyName("temperature_2m")]` on DTO properties (a `JsonNamingPolicy.SnakeCaseLower` in `RefitSettings`
  also works, but explicit attributes are clearer for names like `temperature_2m`).
- `current` takes a comma-separated list. Simplest: pass a single `string current` (a constant in the client), or use
  `[Query(CollectionFormat.Csv)] string[]`.
- Pin `wind_speed_unit=ms` (and leave temperature in °C) so stored units are SI and don't depend on defaults.
- Register with `AddRefitClient<IOpenMeteoForecastApi>().ConfigureHttpClient(c => c.BaseAddress = new Uri(config["OpenMeteo:BaseUrl"]))`.
  No auth header needed. A commercial key would mean a `customer-` host plus `apikey` [1]; keeping the base URL in
  config already covers that.
- Set a short `HttpClient.Timeout` and treat failure as "Conditions unavailable" rather than failing the Trip/Catch
  (relevant to the map's open "weather API unreachable during the demo" item).
- If MET Norway is used instead: add a `User-Agent` header in `ConfigureHttpClient` (from config), round
  coordinates to 4 decimals, and honour `Expires`.

## Attribution

Open-Meteo and MET Norway data are both CC BY 4.0: show a small "Weather data by Open-Meteo.com" credit with a link
in the UI where Conditions are displayed.
