using System.Net;
using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Domain.KnownTrips;
using Kelp.Catches.Infrastructure.RefitInterfaces;
using Refit;

namespace Kelp.Catches.Infrastructure.KnownTrips;

public class TripsLookup : ITripsLookup
{
    private readonly ITripsApi _tripsApi;

    public TripsLookup(ITripsApi tripsApi)
    {
        _tripsApi = tripsApi;
    }

    public async Task<KnownTrip?> FindTripAsync(Guid tripId)
    {
        TripDTO trip;
        try
        {
            trip = await _tripsApi.GetTripAsync(tripId);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        // Any other answer, or none at all (the sidecar or Trips down, the resilience handler's timeout or open
        // circuit, a body that won't deserialise), means Trips can't say. Command handlers take no cancellation
        // token, so no caller's cancellation reaches this call: a cancellation here can only be a timeout on Trips.
        catch (Exception ex)
        {
            throw new TripsUnavailableException("Trips could not be reached, so the Trip could not be checked.", ex);
        }

        return trip.FinishedAt == null
            ? KnownTrip.Started(trip.Id, trip.AnglerId)
            : KnownTrip.Finished(trip.Id, trip.AnglerId);
    }
}
