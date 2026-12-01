using Kelp.Client.Anglers;
using Kelp.Client.Api;
using Kelp.Client.Browser;
using Kelp.Client.Feed;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Trips;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Refit;

namespace Kelp.Client;

public static class DependencyInjection
{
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
            collection.AddSingleton(TimeProvider.System);
            collection.AddSingleton<ActiveTripState>();
            collection.AddScoped<FeedState>();
            return collection;
        }

        /// <summary>
        /// Registers a Refit interface for the gateway. Its routes are relative to <paramref name="gatewayOrigin"/>,
        /// the origin the client was served from, and every call carries <c>X-Angler-Id</c>. Every type it sends or
        /// receives must be listed in <see cref="GatewayJsonContext"/>.
        /// </summary>
        public IHttpClientBuilder AddGatewayApi<TApi>(Uri gatewayOrigin) where TApi : class
        {
            collection.TryAddTransient<AnglerIdHeaderHandler>();

            return collection.AddRefitGeneratedClient<TApi>(GatewayJsonContext.Default)
                .ConfigureHttpClient(client => client.BaseAddress = gatewayOrigin)
                .AddHttpMessageHandler<AnglerIdHeaderHandler>();
        }
    }
}
