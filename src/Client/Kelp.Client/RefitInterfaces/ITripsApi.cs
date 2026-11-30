using Kelp.Trips.Contracts.Models.TripModels;
using Refit;

namespace Kelp.Client.RefitInterfaces;

/// <summary>The Trips service, through the gateway.</summary>
public interface ITripsApi
{
    /// <summary>Starts a Trip for the selected Angler and returns its id. <c>409</c> if they already have one.</summary>
    [Post("/api/trips")]
    Task<Guid> StartTripAsync([Body] StartTripRequest request, CancellationToken cancellationToken = default);

    /// <summary>Every Angler's active Trip.</summary>
    [Get("/api/trips/active")]
    Task<List<ActiveTripResponse>> GetActiveTripsAsync(CancellationToken cancellationToken = default);
}
