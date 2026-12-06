using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

public class RecordTripStartedCommandHandler : ICommandHandler<RecordTripStartedCommand>
{
    private readonly IFeedEntryRepository _feedEntryRepository;

    public RecordTripStartedCommandHandler(IFeedEntryRepository feedEntryRepository)
    {
        _feedEntryRepository = feedEntryRepository;
    }

    public async Task HandleAsync(RecordTripStartedCommand command)
    {
        if (await _feedEntryRepository.HasTripEntryAsync(FeedEntryKind.TripStarted, command.TripId)) return;

        var entry = FeedEntry.TripStarted(command.TripId, command.AnglerId, command.SpotName, command.StartedAt);

        await _feedEntryRepository.AddEntryAsync(entry);
        _feedEntryRepository.AddToOutbox(FeedEntryUpsertedEvent.From(entry));
        await _feedEntryRepository.SaveChangesAsync();
    }
}
