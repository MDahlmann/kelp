using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Domain.Catches;
using Kelp.Catches.Domain.KnownTrips;

namespace Kelp.Catches.Application.Catches;

public class LogCatchCommandHandler : ICommandHandler<LogCatchCommand, Guid>
{
    private readonly ICatchRepository _catchRepository;
    private readonly IKnownTripRepository _knownTripRepository;
    private readonly ITripsLookup _tripsLookup;
    private readonly TimeProvider _timeProvider;

    public LogCatchCommandHandler(ICatchRepository catchRepository, IKnownTripRepository knownTripRepository,
        ITripsLookup tripsLookup, TimeProvider timeProvider)
    {
        _catchRepository = catchRepository;
        _knownTripRepository = knownTripRepository;
        _tripsLookup = tripsLookup;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> HandleAsync(LogCatchCommand command)
    {
        // The local copy first. Trips is asked only on a miss, such as a Trip whose trip-started hasn't arrived yet.
        var knownTrip = await _knownTripRepository.GetKnownTripAsync(command.TripId)
            ?? await LookUpAndStoreTripAsync(command.TripId);

        if (knownTrip.AnglerId != command.AnglerId)
            throw new ForbiddenException("You can only log Catches on your own Trip.");
        if (!knownTrip.IsActive)
            throw new ConflictException("This Trip has been finished, so no more Catches can be logged on it.");

        var species = SpeciesCatalog.Parse(command.Species);
        var location = command.Location is { } l ? new Location(l.Latitude, l.Longitude) : null;
        var loggedCatch = Catch.Log(command.TripId, command.AnglerId, species, command.LengthCm, command.WeightKg,
            command.SpotName, command.Note, location, ServerNowToTheMicrosecond());

        await _catchRepository.AddCatchAsync(loggedCatch);
        _catchRepository.AddToOutbox(new CatchLoggedEvent(
            loggedCatch.Id,
            loggedCatch.TripId,
            loggedCatch.AnglerId,
            SpeciesCatalog.CodeOf(loggedCatch.Species),
            loggedCatch.LengthCm,
            loggedCatch.WeightKg,
            loggedCatch.SpotName,
            loggedCatch.LoggedAt));
        await _catchRepository.SaveChangesAsync();

        return loggedCatch.Id;
    }

    // The answer is stored before the Catch is checked against it, so the next Catch on this Trip needs no call to
    // Trips even if this one is refused. If its trip-started lands in the same instant, the repository keeps that copy.
    private async Task<KnownTrip> LookUpAndStoreTripAsync(Guid tripId)
    {
        var knownTrip = await _tripsLookup.FindTripAsync(tripId)
            ?? throw new KeyNotFoundException($"Trip {tripId} was not found.");

        await _knownTripRepository.AddKnownTripAsync(knownTrip);
        await _knownTripRepository.SaveChangesAsync();

        return knownTrip;
    }

    // The database keeps whole microseconds, but the clock has 100 ns ticks. The event is built before the save, so
    // without this it would carry a LoggedAt a fraction of a microsecond off the one GET /api/catches returns.
    private DateTimeOffset ServerNowToTheMicrosecond()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
