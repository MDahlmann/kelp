using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.ServiceDefaults.Anglers;

public static class DependencyInjection
{
    extension(IServiceCollection collection)
    {
        /// <summary>
        /// Registers <see cref="ICurrentAngler"/>, filled per request by <c>UseCurrentAngler()</c>.
        /// </summary>
        public IServiceCollection AddCurrentAngler()
        {
            collection.AddProblemDetails();
            collection.AddScoped<CurrentAngler>();
            collection.AddScoped<ICurrentAngler>(provider => provider.GetRequiredService<CurrentAngler>());
            return collection;
        }
    }

    extension(IHttpClientBuilder builder)
    {
        /// <summary>
        /// Forwards the incoming <c>X-Angler-Id</c> header on every call this client makes (for example a Refit client
        /// over Dapr service invocation).
        /// </summary>
        public IHttpClientBuilder AddAnglerForwarding()
        {
            builder.Services.AddHttpContextAccessor();
            // A DelegatingHandler must be transient: the client factory builds a new handler chain per lifetime.
            builder.Services.AddTransient<AnglerForwardingHandler>();
            builder.AddHttpMessageHandler<AnglerForwardingHandler>();
            return builder;
        }
    }

    extension(IApplicationBuilder app)
    {
        /// <summary>
        /// Requires a valid <c>X-Angler-Id</c> header on every endpoint except system endpoints, answering <c>401</c>
        /// otherwise. Subscription endpoints (<c>WithTopic</c>) are system endpoints automatically. If the app calls
        /// <c>UseRouting()</c> itself, it must come before this, or every request needs the header.
        /// </summary>
        public IApplicationBuilder UseCurrentAngler()
        {
            app.UseMiddleware<CurrentAnglerMiddleware>();
            return app;
        }
    }

    extension<TBuilder>(TBuilder builder) where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>
        /// Lets the endpoint run without an <c>X-Angler-Id</c> header (for example Conditions' lookup or Dapr's
        /// <c>/dapr/subscribe</c>).
        /// </summary>
        public TBuilder AsSystemEndpoint()
        {
            builder.WithMetadata(new SystemEndpointMetadata());
            return builder;
        }
    }
}
