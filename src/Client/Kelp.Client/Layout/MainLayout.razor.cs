using Kelp.Client.Anglers;
using Microsoft.AspNetCore.Components;

namespace Kelp.Client.Layout;

public partial class MainLayout : IDisposable
{
    /// <summary>The section each tab page fills with its title, shown in the top bar.</summary>
    public const string TitleSection = "top-bar-title";

    [Inject] private SelectedAnglerState SelectedAngler { get; set; } = null!;

    protected override void OnInitialized()
    {
        SelectedAngler.Changed += HandleAnglerChanged;
    }

    private void HandleAnglerChanged() => StateHasChanged();

    public void Dispose()
    {
        SelectedAngler.Changed -= HandleAnglerChanged;
    }
}
