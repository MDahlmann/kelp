using Kelp.Client.RefitInterfaces;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Client.Feed;

/// <summary>
/// The entries the Feed screen shows, newest first, paged backwards with "load older". The screen reloads the first
/// page each time it is opened.
/// </summary>
public class FeedState
{
    public const int PageSize = 20;

    private readonly IFeedApi _feedApi;
    private readonly List<FeedEntryResponse> _entries = [];

    public FeedState(IFeedApi feedApi)
    {
        _feedApi = feedApi;
    }

    public IReadOnlyList<FeedEntryResponse> Entries => _entries;

    /// <summary>Whether the last page was full, so there may be older entries. A wrong guess costs one empty page.</summary>
    public bool CanLoadOlder { get; private set; }

    /// <summary>Replaces the entries with the newest page. Throws if the Feed service can't be reached.</summary>
    public async Task LoadFirstPageAsync(CancellationToken cancellationToken = default)
    {
        var page = await _feedApi.GetFeedAsync(null, PageSize, cancellationToken);
        _entries.Clear();
        Append(page);
    }

    /// <summary>Appends the page before the oldest entry shown. Throws if the Feed service can't be reached.</summary>
    public async Task LoadOlderAsync(CancellationToken cancellationToken = default)
    {
        var before = _entries.Count == 0 ? (DateTimeOffset?)null : _entries[^1].OccurredAt;
        Append(await _feedApi.GetFeedAsync(before, PageSize, cancellationToken));
    }

    private void Append(List<FeedEntryResponse> page)
    {
        _entries.AddRange(page);
        CanLoadOlder = page.Count == PageSize;
    }
}
