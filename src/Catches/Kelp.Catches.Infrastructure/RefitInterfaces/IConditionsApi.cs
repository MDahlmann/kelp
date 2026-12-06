using Refit;

namespace Kelp.Catches.Infrastructure.RefitInterfaces;

/// <summary>The Conditions service's HTTP API, reached through Dapr service invocation.</summary>
public interface IConditionsApi
{
    /// <summary>
    /// The weather at a place for the hour of <paramref name="recordedAt"/>. Conditions answers <c>503</c> if the
    /// weather API fails.
    /// </summary>
    [Get("/api/conditions")]
    Task<ConditionsDTO> GetConditionsAsync(
        double latitude,
        double longitude,
        [Query(Format = "O")] DateTimeOffset recordedAt,
        CancellationToken cancellationToken = default);
}
