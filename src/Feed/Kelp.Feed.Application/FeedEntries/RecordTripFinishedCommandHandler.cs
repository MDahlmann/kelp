using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

public class RecordTripFinishedCommandHandler : ICommandHandler<RecordTripFinishedCommand>
{
    private readonly IFeedEntryRepository _feedEntryRepository;

    public RecordTripFinishedCommandHandler(IFeedEntryRepository feedEntryRepository)
    {
        _feedEntryRepository = feedEntryRepository;
    }

    public async Task HandleAsync(RecordTripFinishedCommand command)
    {
        if (await _feedEntryRepository.HasTripEntryAsync(FeedEntryKind.TripFinished, command.TripId)) return;

        var entry = FeedEntry.TripFinished(command.TripId, command.AnglerId, command.StartedAt, command.FinishedAt, command.CatchCount);

        await _feedEntryRepository.AddEntryAsync(entry);
        _feedEntryRepository.AddToOutbox(FeedEntryUpsertedEvent.From(entry));
        await _feedEntryRepository.SaveChangesAsync();
    }
}
