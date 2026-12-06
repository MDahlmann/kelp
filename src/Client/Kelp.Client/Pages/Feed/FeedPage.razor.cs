using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Client.Feed;
using Kelp.Client.RefitInterfaces;
using Kelp.Feed.Contracts.Models.FeedModels;
using Microsoft.AspNetCore.Components;

namespace Kelp.Client.Pages.Feed;

/// <summary>
/// The Feed, the home screen: every Angler's activity, newest first. It loads the newest page each time it is opened,
/// and "load older" pages back from there. It is the only live screen: it connects to the Feed hub before loading, so
/// nothing falls in the gap, and new entries slide in while changed ones update in place.
/// </summary>
public partial class FeedPage : IAsyncDisposable
{
    private const string LoadFailedMessage = "Couldn't load the Feed. Check your connection and try again.";
    private const string LoadOlderFailedMessage = "Couldn't load older entries. Check your connection and try again.";

    [Inject] private FeedState FeedState { get; set; } = null!;
    [Inject] private AnglerDirectory Anglers { get; set; } = null!;
    [Inject] private ICatchesApi CatchesApi { get; set; } = null!;
    [Inject] private SelectedAnglerState SelectedAngler { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    private bool _isLoading;
    private string? _errorMessage;
    private Func<Task>? _retry;
    private SpeciesDirectory _species = SpeciesDirectory.Empty;
    private FeedHubConnection? _hub;

    // Entries the hub added while the screen was open, which slide in rather than just appear.
    private readonly HashSet<Guid> _arrivedLive = [];

    private IReadOnlyList<FeedEntryViewModel> Entries
        => FeedState.Entries.Select(entry => FeedEntryViewModel.From(entry, Anglers, _species)).ToList();

    protected override async Task OnInitializedAsync()
    {
        _hub = new FeedHubConnection(
            Navigation.ToAbsoluteUri(FeedHubConnection.Path),
            () => SelectedAngler.Angler?.Id,
            HandleEntryUpsertedAsync,
            HandleReconnectedAsync);

        await Task.WhenAll(ConnectThenLoadFirstPageAsync(), LoadSpeciesAsync());
    }

    public async ValueTask DisposeAsync()
    {
        if (_hub is { } hub) await hub.DisposeAsync();
    }

    // Connected first, so an entry saved while the page loads is pushed rather than lost; the upsert absorbs overlap.
    private async Task ConnectThenLoadFirstPageAsync()
    {
        if (_hub is { } hub) await hub.TryStartAsync();
        await LoadFirstPageAsync();
    }

    private Task HandleEntryUpsertedAsync(FeedEntryResponse entry) => InvokeAsync(() =>
    {
        var isNew = !FeedState.Entries.Any(shown => shown.Id == entry.Id);
        FeedState.Upsert(entry);
        if (isNew) _arrivedLive.Add(entry.Id);
        StateHasChanged();
    });

    // Nothing pushed while the connection was down is replayed, so the newest page fills the gap.
    private Task HandleReconnectedAsync() => InvokeAsync(async () =>
    {
        await RunAsync(() => FeedState.MergeFirstPageAsync(), LoadFailedMessage, HandleReconnectedAsync);
        StateHasChanged();
    });

    // Only for showing Species by name: without the list a Catch shows its Species code, so a failure is no notice.
    private async Task LoadSpeciesAsync()
    {
        try
        {
            _species = new SpeciesDirectory(await CatchesApi.GetSpeciesAsync());
        }
        catch (Exception)
        {
            _species = SpeciesDirectory.Empty;
        }
    }

    private Task LoadFirstPageAsync() => RunAsync(() => FeedState.LoadFirstPageAsync(), LoadFailedMessage, ConnectThenLoadFirstPageAsync);

    private Task HandleLoadOlderAsync() => RunAsync(() => FeedState.LoadOlderAsync(), LoadOlderFailedMessage, HandleLoadOlderAsync);

    private async Task HandleRetryAsync()
    {
        if (_retry is { } retry) await retry();
    }

    // Any failure shows the notice with Try again, rather than escaping and breaking the page.
    private async Task RunAsync(Func<Task> load, string failedMessage, Func<Task> retry)
    {
        _isLoading = true;
        _errorMessage = null;

        try
        {
            await load();
        }
        catch (Exception)
        {
            _errorMessage = failedMessage;
            _retry = retry;
        }
        finally
        {
            _isLoading = false;
        }
    }

    // Shown in the browser's own time zone, which WebAssembly reports as the local one.
    private static string FormatOccurredAt(DateTimeOffset occurredAt)
        => occurredAt.ToLocalTime().ToString("d MMM, HH:mm");
}
