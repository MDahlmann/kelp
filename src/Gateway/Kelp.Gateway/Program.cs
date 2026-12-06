using Kelp.Gateway.Endpoints;
using Kelp.Gateway.Feed;
using Kelp.ServiceDefaults;
using Microsoft.AspNetCore.Authentication;

namespace Kelp.Gateway;

public class Program
{
    private const string DaprSidecarAddressKey = "ReverseProxy:Clusters:dapr:Destinations:sidecar:Address";

    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();

        // Every route goes to the gateway's own Dapr sidecar. The route's dapr-app-id header picks the target app,
        // so the sidecar does the service invocation. The sidecar's port is only known at startup.
        var daprHttpPort = builder.Configuration["DAPR_HTTP_PORT"]
            ?? throw new InvalidOperationException("DAPR_HTTP_PORT is not set. Start the gateway with its Dapr sidecar.");
        builder.Configuration[DaprSidecarAddressKey] = $"http://localhost:{daprHttpPort}";

        builder.Services.AddReverseProxy()
            .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

        // The Feed hub signs in the Angler its access token names. The proxied routes need no sign-in: the services
        // check X-Angler-Id themselves.
        builder.Services.AddAuthentication(AnglerAccessTokenHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, AnglerAccessTokenHandler>(AnglerAccessTokenHandler.SchemeName, null);
        builder.Services.AddAuthorization();
        builder.Services.AddSignalR();

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.UseWebAssemblyDebugging();
        }

        // The gateway serves the Blazor client, so the browser only ever talks to this one origin (no CORS).
        app.MapStaticAssets();

        app.UseCloudEvents();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapSubscribeHandler();
        app.MapDefaultEndpoints();
        app.MapFeedEndpoints();
        app.MapFeedSubscriptionEndpoints();
        app.MapReverseProxy();
        app.MapFallbackToFile("index.html");

        await app.RunAsync();
    }
}
