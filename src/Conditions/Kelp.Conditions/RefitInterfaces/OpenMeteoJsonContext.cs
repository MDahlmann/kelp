using System.Text.Json.Serialization;

namespace Kelp.Conditions.RefitInterfaces;

/// <summary>
/// Refit 17 deserialises through source-generated JSON metadata only, so every Open-Meteo response type is listed here.
/// </summary>
[JsonSerializable(typeof(OpenMeteoForecastDTO))]
public partial class OpenMeteoJsonContext : JsonSerializerContext;
