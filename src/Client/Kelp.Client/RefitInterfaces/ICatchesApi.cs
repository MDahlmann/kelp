using Kelp.Catches.Contracts.Models.CatchModels;
using Refit;

namespace Kelp.Client.RefitInterfaces;

/// <summary>The Catches service, through the gateway.</summary>
public interface ICatchesApi
{
    /// <summary>
    /// Logs a Catch on the selected Angler's Trip and returns its id. <c>403</c> if the Trip isn't theirs, <c>404</c>
    /// if Catches doesn't know it, <c>409</c> if it's finished.
    /// </summary>
    [Post("/api/catches")]
    Task<Guid> LogCatchAsync([Body] LogCatchRequest request, CancellationToken cancellationToken = default);

    /// <summary>Every Species a Catch can be, in the fixed list's order.</summary>
    [Get("/api/species")]
    Task<List<SpeciesResponse>> GetSpeciesAsync(CancellationToken cancellationToken = default);
}
