using Kelp.Trips.Contracts.Models.TripModels;
using Refit;

namespace Kelp.Bff.RefitInterfaces;

/// <summary>Trips' HTTP API, reached through Dapr service invocation with the Angler's header forwarded.</summary>
public interface ITripsApi
{
    /// <summary>Gets a Trip. Trips answers <c>404</c> if it doesn't know the Trip.</summary>
    [Get("/api/trips/{id}")]
    Task<TripResponse> GetTripAsync(Guid id, CancellationToken cancellationToken = default);
}
