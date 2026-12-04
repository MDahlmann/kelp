using Kelp.Catches.Contracts.Models.CatchModels;
using Refit;

namespace Kelp.Bff.RefitInterfaces;

/// <summary>Catches' HTTP API, reached through Dapr service invocation with the Angler's header forwarded.</summary>
public interface ICatchesApi
{
    /// <summary>Every Catch logged on the Trip. An unknown Trip has none.</summary>
    [Get("/api/catches")]
    Task<List<CatchResponse>> GetCatchesAsync(Guid tripId, CancellationToken cancellationToken = default);
}
