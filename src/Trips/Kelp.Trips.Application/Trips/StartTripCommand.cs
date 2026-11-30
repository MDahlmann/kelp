using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Trips.Application.Trips;

public record StartTripCommand(Guid AnglerId, string? SpotName, LocationRequest? Location) : ICommand<Guid>;
