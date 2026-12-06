using System.Text.Json;
using System.Text.Json.Serialization;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Bff.RefitInterfaces;

/// <summary>
/// Refit 17 deserialises through source-generated JSON metadata only, so every Trips and Catches response type the Bff
/// reads is listed here. Web defaults (camelCase), the way the services serialise.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(TripResponse))]
[JsonSerializable(typeof(List<CatchResponse>))]
// Trips and Catches each have their own ConditionsResponse, nested in TripResponse and CatchResponse, so the generator
// needs a distinct name for each.
[JsonSerializable(typeof(Kelp.Trips.Contracts.Models.TripModels.ConditionsResponse), TypeInfoPropertyName = "TripConditionsResponse")]
[JsonSerializable(typeof(Kelp.Catches.Contracts.Models.CatchModels.ConditionsResponse), TypeInfoPropertyName = "CatchConditionsResponse")]
public partial class BackendsJsonContext : JsonSerializerContext;
