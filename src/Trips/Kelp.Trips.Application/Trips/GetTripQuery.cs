using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Trips.Application.Trips;

/// <summary>One Trip by id. Its handler throws <see cref="KeyNotFoundException"/> if there is none.</summary>
public record GetTripQuery(Guid Id) : IQuery<TripResponse>;
