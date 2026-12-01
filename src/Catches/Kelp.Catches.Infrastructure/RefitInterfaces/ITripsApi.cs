using Refit;

namespace Kelp.Catches.Infrastructure.RefitInterfaces;

/// <summary>Trips' HTTP API, reached through Dapr service invocation.</summary>
public interface ITripsApi
{
    /// <summary>Gets a Trip. Trips answers <c>404</c> if it doesn't know the Trip.</summary>
    [Get("/api/trips/{id}")]
    Task<TripDTO> GetTripAsync(Guid id, CancellationToken cancellationToken = default);
}
