using System.Text.Json;
using System.Text.Json.Serialization;
using Kelp.Client.Anglers;
using Kelp.Client.Api;
using Kelp.Client.Browser;
using Kelp.Client.Trips;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Refit;

namespace Kelp.Client;

public static class DependencyInjection
{
    // The services serialise enums as strings, so the client reads and writes them the same way.
    private static readonly RefitSettings GatewayRefitSettings = new(new SystemTextJsonContentSerializer(
        new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } }));

    extension(IServiceCollection collection)
    {
        public IServiceCollection AddClientServices(AnglerDirectory anglerDirectory)
        {
            // Singletons rather than the default Scoped: IHttpClientFactory builds its handlers in a scope of its own,
            // so a scoped SelectedAnglerState would give AnglerIdHeaderHandler a copy with no Angler in it.
            collection.AddSingleton(anglerDirectory);
            collection.AddSingleton<IBrowserStorage, LocalBrowserStorage>();
            collection.AddSingleton<SelectedAnglerState>();
            collection.AddSingleton<IBrowserGeolocation, BrowserGeolocation>();
            collection.AddSingleton<ActiveTripState>();
            return collection;
        }

        /// <summary>
        /// Registers a Refit interface for the gateway. Its routes are relative to <paramref name="gatewayOrigin"/>,
        /// the origin the client was served from, and every call carries <c>X-Angler-Id</c>.
        /// </summary>
        public IHttpClientBuilder AddGatewayApi<TApi>(Uri gatewayOrigin) where TApi : class
        {
            collection.TryAddTransient<AnglerIdHeaderHandler>();

            return collection.AddRefitGeneratedClient<TApi>(GatewayRefitSettings)
                .ConfigureHttpClient(client => client.BaseAddress = gatewayOrigin)
                .AddHttpMessageHandler<AnglerIdHeaderHandler>();
        }
    }
}
