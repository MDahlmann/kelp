using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Trips.Application.Trips;

/// <summary>One Angler's Trips, newest first. An Angler with no Trips has an empty list.</summary>
public record GetAnglerTripsQuery(Guid AnglerId) : IQuery<List<TripResponse>>;
