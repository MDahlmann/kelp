using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

public class RecordCatchLoggedCommandHandler : ICommandHandler<RecordCatchLoggedCommand>
{
    private readonly IFeedEntryRepository _feedEntryRepository;

    public RecordCatchLoggedCommandHandler(IFeedEntryRepository feedEntryRepository)
    {
        _feedEntryRepository = feedEntryRepository;
    }

    public async Task HandleAsync(RecordCatchLoggedCommand command)
    {
        if (await _feedEntryRepository.HasCatchEntryAsync(FeedEntryKind.CatchLogged, command.CatchId)) return;

        var entry = FeedEntry.CatchLogged(
            command.CatchId,
            command.TripId,
            command.AnglerId,
            command.Species,
            command.LengthCm,
            command.WeightKg,
            command.SpotName,
            command.LoggedAt);

        await _feedEntryRepository.AddEntryAsync(entry);
        _feedEntryRepository.AddToOutbox(FeedEntryUpsertedEvent.From(entry));
        await _feedEntryRepository.SaveChangesAsync();
    }
}
