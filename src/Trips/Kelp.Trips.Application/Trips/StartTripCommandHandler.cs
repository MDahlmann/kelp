using Kelp.Trips.Domain.Trips;

namespace Kelp.Trips.Application.Trips;

public class StartTripCommandHandler : ICommandHandler<StartTripCommand, Guid>
{
    private readonly ITripRepository _tripRepository;
    private readonly TimeProvider _timeProvider;

    public StartTripCommandHandler(ITripRepository tripRepository, TimeProvider timeProvider)
    {
        _tripRepository = tripRepository;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> HandleAsync(StartTripCommand command)
    {
        if (await _tripRepository.HasActiveTripAsync(command.AnglerId))
            throw new ConflictException(StartTripMessages.AlreadyActive);

        var startLocation = command.Location is { } location ? new Location(location.Latitude, location.Longitude) : null;
        var trip = Trip.Start(command.AnglerId, command.SpotName, startLocation, _timeProvider.GetUtcNowToTheMicrosecond());

        await _tripRepository.AddTripAsync(trip);
        _tripRepository.AddToOutbox(new TripStartedEvent(trip.Id, trip.AnglerId, trip.SpotName, trip.StartedAt));
        await _tripRepository.SaveChangesAsync();

        return trip.Id;
    }
}
