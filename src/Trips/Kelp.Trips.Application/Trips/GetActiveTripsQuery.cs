using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Trips.Application.Trips;

/// <summary>Every Angler's active Trip.</summary>
public record GetActiveTripsQuery : IQuery<List<ActiveTripResponse>>;
