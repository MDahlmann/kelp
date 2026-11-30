using System.Text.Json;
using System.Text.Json.Serialization;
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
[JsonSerializable(typeof(List<FeedEntryResponse>))]
public partial class GatewayJsonContext : JsonSerializerContext;
