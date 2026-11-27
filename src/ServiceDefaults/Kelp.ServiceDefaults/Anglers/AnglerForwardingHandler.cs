using Microsoft.AspNetCore.Http;

namespace Kelp.ServiceDefaults.Anglers;

/// <summary>
/// Copies the incoming request's <c>X-Angler-Id</c> header onto an outgoing service call, so the called service
/// sees the same Angler (Bff → Trips/Catches, the Catches → Trips fallback).
/// </summary>
public class AnglerForwardingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AnglerForwardingHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var incoming = _httpContextAccessor.HttpContext?.Request.Headers[AnglerHeader.Name].ToString();
        if (!string.IsNullOrEmpty(incoming) && !request.Headers.Contains(AnglerHeader.Name))
        {
            request.Headers.TryAddWithoutValidation(AnglerHeader.Name, incoming);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
