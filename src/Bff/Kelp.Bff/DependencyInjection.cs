using Dapr.Client;
using Kelp.Bff.RefitInterfaces;
using Kelp.Bff.TripDetail;
using Kelp.ServiceDefaults.Anglers;
using Refit;

namespace Kelp.Bff;

public static class DependencyInjection
{
    // Dapr's InvocationHandler turns http://trips/... into a call through the sidecar to the app with this id. Service
    // discovery passes the host through only because the AppHost gives the Bff no reference to Trips or Catches: a
    // WithReference on bff would make it rewrite the host before Dapr sees it, and break the call.
    private const string TripsAppId = "trips";
    private const string CatchesAppId = "catches";

    extension(IServiceCollection collection)
    {
        public IServiceCollection AddBffServices()
        {
            collection.AddRefitGeneratedClient<ITripsApi>(BackendsJsonContext.Default)
                .ConfigureHttpClient(client => client.BaseAddress = new Uri($"http://{TripsAppId}"))
                .AddHttpMessageHandler(() => new InvocationHandler())
                .AddAnglerForwarding();
            collection.AddRefitGeneratedClient<ICatchesApi>(BackendsJsonContext.Default)
                .ConfigureHttpClient(client => client.BaseAddress = new Uri($"http://{CatchesAppId}"))
                .AddHttpMessageHandler(() => new InvocationHandler())
                .AddAnglerForwarding();
            collection.AddScoped<TripDetailComposer>();
            return collection;
        }
    }
}
