using Refit;

namespace Kelp.Client.RefitInterfaces;

/// <summary>The Bff's composed views, through the gateway.</summary>
public interface IViewsApi
{
    /// <summary>
    /// A Trip with its Catches, for any Angler's Trip. <c>404</c> if Trips doesn't know it, <c>503</c> if Trips can't
    /// be reached. When only Catches can't be reached, the Trip still comes back, flagged.
    /// </summary>
    [Get("/api/views/trip-detail/{tripId}")]
    Task<TripDetailResponse> GetTripDetailAsync(Guid tripId, CancellationToken cancellationToken = default);
}
