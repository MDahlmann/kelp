using Kelp.Feed.Contracts.Models.FeedModels;
using Refit;

namespace Kelp.Client.RefitInterfaces;

/// <summary>The Feed service, through the gateway.</summary>
public interface IFeedApi
{
    /// <summary>
    /// One page of the Feed, newest first: the entries that occurred before <paramref name="before"/>, or the newest
    /// ones when it's <c>null</c>. <paramref name="before"/> goes in round-trip format, because the server keeps
    /// microseconds and a coarser value would skip or repeat entries at a page boundary.
    /// </summary>
    [Get("/api/feed")]
    Task<List<FeedEntryResponse>> GetFeedAsync(
        [Query(Format = "O")] DateTimeOffset? before = null,
        int? take = null,
        CancellationToken cancellationToken = default);
}
