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
public partial class BackendsJsonContext : JsonSerializerContext;
