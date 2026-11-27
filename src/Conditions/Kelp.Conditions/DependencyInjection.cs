using Kelp.Conditions.Lookup;
using Kelp.Conditions.RefitInterfaces;
using Microsoft.Extensions.Options;
using Refit;

namespace Kelp.Conditions;

public static class DependencyInjection
{
    // Callers give up on a Conditions lookup after 5 s (dapr/components/resiliency.yaml), so the weather call has to
    // finish well before that. HttpClient.Timeout bounds the whole call, the standard resilience retries included.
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

            collection.AddRefitGeneratedClient<IOpenMeteoForecastApi>(OpenMeteoJsonContext.Default)
                .ConfigureHttpClient((services, client) =>
                {
                    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<OpenMeteoOptions>>().Value.BaseUrl);
                    client.Timeout = OpenMeteoTimeout;
                });

            collection.AddScoped<ConditionsLookup>();

            return collection;
        }
    }
}
