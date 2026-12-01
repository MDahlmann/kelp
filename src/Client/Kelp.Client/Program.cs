using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace Kelp.Client;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);

        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        // The gateway serves the client, so its origin is also where the API lives (no CORS).
        var gatewayOrigin = new Uri(builder.HostEnvironment.BaseAddress);

        builder.Services.AddClientServices(await LoadAnglerDirectoryAsync(gatewayOrigin));
        builder.Services.AddGatewayApi<ITripsApi>(gatewayOrigin);
        builder.Services.AddGatewayApi<ICatchesApi>(gatewayOrigin);
        builder.Services.AddGatewayApi<IFeedApi>(gatewayOrigin);
        builder.Services.AddGatewayApi<IViewsApi>(gatewayOrigin);

        var host = builder.Build();

        // Restore the remembered Angler before the first render, so a returning Angler never sees the picker flash.
        await host.Services.GetRequiredService<SelectedAnglerState>().InitializeAsync();

        await host.RunAsync();
    }

    private static async Task<AnglerDirectory> LoadAnglerDirectoryAsync(Uri gatewayOrigin)
    {
        using var http = new HttpClient { BaseAddress = gatewayOrigin };
        return AnglerDirectory.FromJson(await http.GetStringAsync("anglers.json"));
    }
}
