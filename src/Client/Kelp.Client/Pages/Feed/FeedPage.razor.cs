using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Client.Feed;
using Kelp.Client.RefitInterfaces;
using Microsoft.AspNetCore.Components;

namespace Kelp.Client.Pages.Feed;

/// <summary>
/// The Feed, the home screen: every Angler's activity, newest first. It loads the newest page each time it is opened,
/// and "load older" pages back from there.
/// </summary>
public partial class FeedPage
{
    private const string LoadFailedMessage = "Couldn't load the Feed. Check your connection and try again.";
    private const string LoadOlderFailedMessage = "Couldn't load older entries. Check your connection and try again.";

    [Inject] private FeedState FeedState { get; set; } = null!;
    [Inject] private AnglerDirectory Anglers { get; set; } = null!;
    [Inject] private ICatchesApi CatchesApi { get; set; } = null!;

    private bool _isLoading;
    private string? _errorMessage;
    private Func<Task>? _retry;
    private SpeciesDirectory _species = SpeciesDirectory.Empty;

    private IReadOnlyList<FeedEntryViewModel> Entries
        => FeedState.Entries.Select(entry => FeedEntryViewModel.From(entry, Anglers, _species)).ToList();

    protected override async Task OnInitializedAsync()
    {
        await Task.WhenAll(LoadFirstPageAsync(), LoadSpeciesAsync());
    }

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

    private Task LoadFirstPageAsync() => RunAsync(() => FeedState.LoadFirstPageAsync(), LoadFailedMessage, LoadFirstPageAsync);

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
