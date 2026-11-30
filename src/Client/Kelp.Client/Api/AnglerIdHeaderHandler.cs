using Kelp.Client.Anglers;

namespace Kelp.Client.Api;

/// <summary>
/// Adds the selected Angler's id as <c>X-Angler-Id</c> to every call to the gateway (ADR 0001). With no Angler
/// selected the header is left off, and the services answer <c>401</c>.
/// </summary>
public class AnglerIdHeaderHandler : DelegatingHandler
{
    public const string HeaderName = "X-Angler-Id";

    private readonly SelectedAnglerState _selectedAngler;

    public AnglerIdHeaderHandler(SelectedAnglerState selectedAngler)
    {
        _selectedAngler = selectedAngler;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (_selectedAngler.Angler is { } angler)
        {
            request.Headers.Remove(HeaderName);
            request.Headers.Add(HeaderName, angler.Id.ToString());
        }

        return base.SendAsync(request, cancellationToken);
    }
}
