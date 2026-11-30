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
        var trip = Trip.Start(command.AnglerId, command.SpotName, startLocation, ServerNowToTheMicrosecond());

        await _tripRepository.AddTripAsync(trip);
        _tripRepository.AddToOutbox(new TripStartedEvent(trip.Id, trip.AnglerId, trip.SpotName, trip.StartedAt));
        await _tripRepository.SaveChangesAsync();

        return trip.Id;
    }

    // The database keeps whole microseconds, but the clock has 100 ns ticks. The event is built before the save, so
    // without this it would carry a start time a fraction of a microsecond off the one GET /api/trips returns.
    private DateTimeOffset ServerNowToTheMicrosecond()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
