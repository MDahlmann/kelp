using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kelp.Catches.Infrastructure.RefitInterfaces;

/// <summary>
/// Refit 17 deserialises through source-generated JSON metadata only, so every Conditions response type is listed
/// here. Web defaults (camelCase), the way Conditions serialises.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ConditionsDTO))]
public partial class ConditionsJsonContext : JsonSerializerContext;
