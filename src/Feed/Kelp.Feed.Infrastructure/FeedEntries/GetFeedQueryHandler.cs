using Kelp.Feed.Application;
using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Contracts.Models.FeedModels;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Feed.Infrastructure.FeedEntries;

public class GetFeedQueryHandler : IQueryHandler<GetFeedQuery, List<FeedEntryResponse>>
{
    private readonly FeedDbContext _db;

    public GetFeedQueryHandler(FeedDbContext db)
    {
        _db = db;
    }

    // Keyset paging on OccurredAt alone, as the API's before parameter defines it. Timestamps are kept to the
    // microsecond, so two entries sharing one across a page boundary isn't a case worth a second key.
    public async Task<List<FeedEntryResponse>> HandleAsync(GetFeedQuery query)
    {
        var entries = _db.FeedEntries.AsNoTracking();
        if (query.Before is { } before) entries = entries.Where(f => f.OccurredAt < before);

        return await entries
            .OrderByDescending(f => f.OccurredAt)
            .ThenByDescending(f => f.Id)
            .Take(query.Take)
            .Select(f => new FeedEntryResponse(
                f.Id,
                ToResponseKind(f.Kind),
                f.AnglerId,
                f.OccurredAt,
                f.TripId,
                f.CatchId,
                f.SpotName,
                f.Species,
                f.LengthCm,
                f.WeightKg,
                f.StartedAt,
                f.FinishedAt,
                f.CatchCount,
                f.Conditions == null
                    ? null
                    : new ConditionsResponse(
                        f.Conditions.TemperatureC,
                        f.Conditions.WindSpeedMs,
                        f.Conditions.WindDirectionDeg,
                        f.Conditions.WeatherCode,
                        f.Conditions.ObservedAt)))
            .ToListAsync();
    }

    // Runs in the final projection, after the row is read. Mapped by name so the two enums can't drift silently.
    private static FeedEntryKind ToResponseKind(Domain.FeedEntries.FeedEntryKind kind) => kind switch
    {
        Domain.FeedEntries.FeedEntryKind.TripStarted => FeedEntryKind.TripStarted,
        Domain.FeedEntries.FeedEntryKind.CatchLogged => FeedEntryKind.CatchLogged,
        Domain.FeedEntries.FeedEntryKind.TripFinished => FeedEntryKind.TripFinished,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}
