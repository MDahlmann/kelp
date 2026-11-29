namespace Kelp.ServiceDefaults.Anglers;

/// <summary>
/// The trusted header that carries the acting Angler's id (ADR 0001).
/// </summary>
public static class AnglerHeader
{
    public const string Name = "X-Angler-Id";

    /// <summary>
    /// Parses a header value into an Angler id. Anything that isn't a non-empty Guid is malformed.
    /// </summary>
    public static bool TryParse(string? value, out Guid anglerId)
        => Guid.TryParse(value, out anglerId) && anglerId != Guid.Empty;
}
