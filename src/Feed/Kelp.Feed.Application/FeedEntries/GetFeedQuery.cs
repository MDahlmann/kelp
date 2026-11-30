using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Feed.Application.FeedEntries;

/// <summary>
/// One page of the Feed, newest first: at most <see cref="Take"/> entries that occurred before <see cref="Before"/>,
/// or the newest ones when it's <c>null</c>.
/// </summary>
public record GetFeedQuery : IQuery<List<FeedEntryResponse>>
{
    public const int DefaultTake = 20;
    public const int MaxTake = 100;

    /// <param name="take">How many entries to return: <see cref="DefaultTake"/> when <c>null</c>, and kept between 1 and <see cref="MaxTake"/>.</param>
    public GetFeedQuery(DateTimeOffset? before, int? take)
    {
        Before = before;
        Take = Math.Clamp(take ?? DefaultTake, 1, MaxTake);
    }

    public DateTimeOffset? Before { get; }
    public int Take { get; }
}
