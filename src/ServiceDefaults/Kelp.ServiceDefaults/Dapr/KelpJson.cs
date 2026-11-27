using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kelp.ServiceDefaults.Dapr;

/// <summary>
/// The JSON settings every kelp service uses on HTTP, Dapr and the outbox: web defaults (camelCase) with enums as
/// strings.
/// </summary>
public static class KelpJson
{
    public static JsonSerializerOptions SerializerOptions { get; } = Configure(new JsonSerializerOptions(JsonSerializerDefaults.Web));

    /// <summary>
    /// Applies kelp's settings on top of <paramref name="options"/>.
    /// </summary>
    public static JsonSerializerOptions Configure(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
