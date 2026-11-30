using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Feed.Application.FeedEntries;

/// <summary>
/// One page of the Feed, newest first: the entries that occurred before <see cref="Before"/>, or the newest ones when
/// it's <c>null</c>. <see cref="Take"/> is kept between 1 and <see cref="MaxTake"/>, and is
/// <see cref="DefaultTake"/> when <c>null</c>.
/// </summary>
public record GetFeedQuery(DateTimeOffset? Before, int? Take) : IQuery<List<FeedEntryResponse>>
{
    public const int DefaultTake = 20;
    public const int MaxTake = 100;

    public int PageSize => Math.Clamp(Take ?? DefaultTake, 1, MaxTake);
}
