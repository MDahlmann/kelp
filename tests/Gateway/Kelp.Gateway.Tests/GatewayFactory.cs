using Kelp.Gateway.Feed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;

namespace Kelp.Gateway.Tests;

/// <summary>
/// Runs the gateway without a sidecar. YARP is pointed at a sidecar port nothing listens on, which these tests never
/// reach: they cover only the Feed hub and its relay.
/// </summary>
public class GatewayFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("DAPR_HTTP_PORT", "3500");
    }

    /// <summary>
    /// A SignalR client for the Feed hub that sends <paramref name="accessToken"/>, or none when it's <c>null</c>. Long
    /// polling runs over the test server's handler; SignalR's client then sends the token as a Bearer header.
    /// </summary>
    public HubConnection CreateFeedHubConnection(string? accessToken)
        => new HubConnectionBuilder()
            .WithUrl(new Uri(Server.BaseAddress, FeedHub.Path.TrimStart('/')), options =>
            {
                options.HttpMessageHandlerFactory = _ => Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult(accessToken);
            })
            .Build();
}
