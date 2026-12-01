using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Domain.Catches;

namespace Kelp.Catches.Application.Catches;

public class LogCatchCommandHandler : ICommandHandler<LogCatchCommand, Guid>
{
    private readonly ICatchRepository _catchRepository;
    private readonly IKnownTripRepository _knownTripRepository;
    private readonly TimeProvider _timeProvider;

    public LogCatchCommandHandler(ICatchRepository catchRepository, IKnownTripRepository knownTripRepository, TimeProvider timeProvider)
    {
        _catchRepository = catchRepository;
        _knownTripRepository = knownTripRepository;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> HandleAsync(LogCatchCommand command)
    {
        // Only the local copy for now: a Trip whose trip-started hasn't reached Catches is 404 until the Trips
        // fallback arrives (#26).
        var knownTrip = await _knownTripRepository.GetKnownTripAsync(command.TripId)
            ?? throw new KeyNotFoundException($"Trip {command.TripId} was not found.");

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

    // The database keeps whole microseconds, but the clock has 100 ns ticks. The event is built before the save, so
    // without this it would carry a LoggedAt a fraction of a microsecond off the one GET /api/catches returns.
    private DateTimeOffset ServerNowToTheMicrosecond()
    {
        var now = _timeProvider.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
