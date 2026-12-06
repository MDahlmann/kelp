using Kelp.Trips.Contracts.Models.TripModels;
using Refit;

namespace Kelp.Client.RefitInterfaces;

/// <summary>The Trips service, through the gateway.</summary>
public interface ITripsApi
{
    /// <summary>Starts a Trip for the selected Angler and returns its id. <c>409</c> if they already have one.</summary>
    [Post("/api/trips")]
    Task<Guid> StartTripAsync([Body] StartTripRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finishes the selected Angler's own Trip. <c>403</c> if it is another Angler's, <c>409</c> if it is already finished.
    /// </summary>
    [Post("/api/trips/{tripId}/finish")]
    Task FinishTripAsync(Guid tripId, CancellationToken cancellationToken = default);

    /// <summary>One Angler's Trips, newest first, whether they are the selected Angler or another.</summary>
    [Get("/api/trips")]
    Task<List<TripResponse>> GetAnglerTripsAsync([Query] Guid anglerId, CancellationToken cancellationToken = default);

    /// <summary>Every Angler's active Trip.</summary>
    [Get("/api/trips/active")]
    Task<List<ActiveTripResponse>> GetActiveTripsAsync(CancellationToken cancellationToken = default);
}
