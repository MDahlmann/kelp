using Kelp.Client.RefitInterfaces;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Client.Feed;

/// <summary>
/// The entries the Feed screen shows, newest first, paged backwards with "load older". The screen reloads the first
/// page each time it is opened, upserts the entries the Feed hub pushes, and merges the first page after a reconnect.
/// </summary>
public class FeedState
{
    public const int Take = 20;

    private readonly IFeedApi _feedApi;
    private readonly List<FeedEntryResponse> _entries = [];

    // Entries the hub pushed while a first page was loading. The page may have been read before they were saved.
    private List<FeedEntryResponse>? _pushedWhileLoading;

    public FeedState(IFeedApi feedApi)
    {
        _feedApi = feedApi;
    }

    public IReadOnlyList<FeedEntryResponse> Entries => _entries;

    /// <summary>Whether the last page was full, so there may be older entries. A wrong guess costs one empty page.</summary>
    public bool CanLoadOlder { get; private set; }

    /// <summary>
    /// Replaces the entries with the newest page, keeping any the hub pushed meanwhile. Throws if the Feed service can't
    /// be reached.
    /// </summary>
    public async Task LoadFirstPageAsync(CancellationToken cancellationToken = default)
    {
        var (page, pushed) = await FetchFirstPageAsync(cancellationToken);
        ReplaceWith(page, pushed);
    }

    /// <summary>
    /// Merges the newest page into the entries, for after the hub reconnects: what changed while it was down is added or
    /// updated in place, and older pages already loaded stay. When the whole page is newer than every shown entry, what
    /// lies between is unknown, so the entries start over from the page instead. Throws if the Feed service can't be
    /// reached.
    /// </summary>
    public async Task MergeFirstPageAsync(CancellationToken cancellationToken = default)
    {
        var (page, pushed) = await FetchFirstPageAsync(cancellationToken);

        var reachesShownEntries = page.Count < Take || (_entries.Count > 0 && page[^1].OccurredAt <= _entries[0].OccurredAt);
        if (!reachesShownEntries || _entries.Count == 0)
        {
            ReplaceWith(page, pushed);
            return;
        }

        // Pushed entries go last: the page may have been read before they were saved, so they are the newer version.
        foreach (var entry in page) Upsert(entry);
        foreach (var entry in pushed) Upsert(entry);
    }

    /// <summary>Appends the page before the oldest entry shown. Throws if the Feed service can't be reached.</summary>
    public async Task LoadOlderAsync(CancellationToken cancellationToken = default)
    {
        var before = _entries.Count == 0 ? (DateTimeOffset?)null : _entries[^1].OccurredAt;
        Append(await _feedApi.GetFeedAsync(before, Take, cancellationToken));
    }

    /// <summary>
    /// Adds an entry pushed by the Feed hub, placed by its OccurredAt, or replaces the shown entry it changes. An entry
    /// is identified by its Kind and its Trip, or its Catch for a CatchLogged entry. A new entry older than every shown
    /// one is left out while older pages remain: "load older" fetches it in its place, rather than skip what lies between.
    /// </summary>
    public void Upsert(FeedEntryResponse entry)
    {
        _pushedWhileLoading?.Add(entry);

        var shownIndex = _entries.FindIndex(shown => IsSameEntry(shown, entry));
        if (shownIndex >= 0 && _entries[shownIndex].OccurredAt == entry.OccurredAt)
        {
            _entries[shownIndex] = entry;
            return;
        }

        if (shownIndex >= 0) _entries.RemoveAt(shownIndex);

        var index = _entries.FindIndex(shown => shown.OccurredAt < entry.OccurredAt);
        if (index < 0 && CanLoadOlder) return;

        _entries.Insert(index < 0 ? _entries.Count : index, entry);
    }

    // The newest page, plus the entries the hub pushed while it was being fetched.
    private async Task<(List<FeedEntryResponse> Page, List<FeedEntryResponse> Pushed)> FetchFirstPageAsync(CancellationToken cancellationToken)
    {
        _pushedWhileLoading = [];
        try
        {
            var page = await _feedApi.GetFeedAsync(null, Take, cancellationToken);
            return (page, _pushedWhileLoading);
        }
        finally
        {
            _pushedWhileLoading = null;
        }
    }

    private void ReplaceWith(List<FeedEntryResponse> page, List<FeedEntryResponse> pushed)
    {
        _entries.Clear();
        Append(page);
        foreach (var entry in pushed) Upsert(entry);
    }

    // Feed's own natural key for an entry: one per Kind and Trip, or per Kind and Catch.
    private static bool IsSameEntry(FeedEntryResponse a, FeedEntryResponse b)
        => a.Kind == b.Kind && a.TripId == b.TripId && a.CatchId == b.CatchId;

    private void Append(List<FeedEntryResponse> page)
    {
        _entries.AddRange(page);
        CanLoadOlder = page.Count == Take;
    }
}
