using System.Security.Claims;
using System.Text.Encodings.Web;
using Kelp.ServiceDefaults.Anglers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Kelp.Gateway.Feed;

/// <summary>
/// Signs in the Angler a Feed hub connection names. Browsers can't set headers on a WebSocket, so SignalR's
/// <c>AccessTokenProvider</c> sends the Angler id as the <c>access_token</c> query string; SignalR's own client sends
/// the same token as a <c>Bearer</c> header on negotiate and on non-WebSocket transports, so that is read too. The id is
/// trusted as it is, like <c>X-Angler-Id</c> (ADR 0001), and becomes the connection's user identifier.
/// </summary>
public class AnglerAccessTokenHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "AnglerAccessToken";

    private const string AccessTokenQueryKey = "access_token";
    private const string BearerPrefix = "Bearer ";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = ReadToken();
        if (string.IsNullOrEmpty(token)) return Task.FromResult(AuthenticateResult.NoResult());
        if (!AnglerHeader.TryParse(token, out var anglerId))
            return Task.FromResult(AuthenticateResult.Fail("The access token is not an Angler id."));

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, anglerId.ToString())], SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private string? ReadToken()
    {
        var queryToken = Request.Query[AccessTokenQueryKey].ToString();
        if (!string.IsNullOrEmpty(queryToken)) return queryToken;

        var authorization = Request.Headers.Authorization.ToString();
        return authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase) ? authorization[BearerPrefix.Length..] : null;
    }
}
