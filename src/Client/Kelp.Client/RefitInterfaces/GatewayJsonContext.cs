using System.Text.Json;
using System.Text.Json.Serialization;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Feed.Contracts.Models.FeedModels;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.RefitInterfaces;

/// <summary>
/// Refit 17 reads and writes JSON through source-generated metadata only, so every request and response type a gateway
/// Refit interface uses must be listed here. A missing type fails at runtime, not at build time. Web defaults
/// (camelCase) with enums as strings, the way the services serialise.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(Guid))]
[JsonSerializable(typeof(StartTripRequest))]
[JsonSerializable(typeof(List<ActiveTripResponse>))]
[JsonSerializable(typeof(List<TripResponse>))]
[JsonSerializable(typeof(List<FeedEntryResponse>))]
[JsonSerializable(typeof(LogCatchRequest))]
// Trips and Catches each have their own LocationRequest (ADR 0003), so the generator needs a distinct name for each.
[JsonSerializable(typeof(Kelp.Trips.Contracts.Models.TripModels.LocationRequest), TypeInfoPropertyName = "TripLocationRequest")]
[JsonSerializable(typeof(Kelp.Catches.Contracts.Models.CatchModels.LocationRequest), TypeInfoPropertyName = "CatchLocationRequest")]
// Trips, Catches and Feed each have their own ConditionsResponse too, nested in TripResponse, CatchResponse and
// FeedEntryResponse.
[JsonSerializable(typeof(Kelp.Trips.Contracts.Models.TripModels.ConditionsResponse), TypeInfoPropertyName = "TripConditionsResponse")]
[JsonSerializable(typeof(Kelp.Catches.Contracts.Models.CatchModels.ConditionsResponse), TypeInfoPropertyName = "CatchConditionsResponse")]
[JsonSerializable(typeof(Kelp.Feed.Contracts.Models.FeedModels.ConditionsResponse), TypeInfoPropertyName = "FeedConditionsResponse")]
[JsonSerializable(typeof(List<SpeciesResponse>))]
[JsonSerializable(typeof(TripDetailResponse))]
public partial class GatewayJsonContext : JsonSerializerContext;
