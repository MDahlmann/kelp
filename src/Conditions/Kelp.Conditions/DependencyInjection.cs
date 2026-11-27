using Kelp.Conditions.Lookup;
using Kelp.Conditions.RefitInterfaces;
using Microsoft.Extensions.Options;
using Refit;

namespace Kelp.Conditions;

public static class DependencyInjection
{
    // Callers give up on a Conditions lookup after 5 s (dapr/components/resiliency.yaml), so the weather call has to
    // finish well before that.
    private static readonly TimeSpan OpenMeteoTimeout = TimeSpan.FromSeconds(3);

    extension(IServiceCollection collection)
    {
        public IServiceCollection AddConditionsServices(IConfiguration configuration)
        {
            collection.AddOptions<OpenMeteoOptions>()
                .Bind(configuration.GetSection(OpenMeteoOptions.SectionName))
                .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _),
                    $"{OpenMeteoOptions.SectionName}:{nameof(OpenMeteoOptions.BaseUrl)} must be an absolute URL.")
                .ValidateOnStart();

            // RemoveAllResilienceHandlers is still marked experimental in Microsoft.Extensions.Http.Resilience 10.11.1
            // (pinned exactly), hence the suppression.
#pragma warning disable EXTEXP0001
            collection.AddRefitGeneratedClient<IOpenMeteoForecastApi>(OpenMeteoJsonContext.Default)
                .ConfigureHttpClient((services, client) =>
                {
                    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<OpenMeteoOptions>>().Value.BaseUrl);
                    client.Timeout = OpenMeteoTimeout;
                })
                // The caller's Dapr resiliency policy already retries the whole lookup, so the ServiceDefaults
                // retries would only multiply the calls to Open-Meteo.
                .RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

            collection.AddScoped<ConditionsLookup>();

            return collection;
        }
    }
}
