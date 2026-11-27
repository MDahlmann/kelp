using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kelp.ServiceDefaults.Outbox;

public static class DependencyInjection
{
    extension(IServiceCollection collection)
    {
        /// <summary>
        /// Runs <see cref="OutboxPublisher{TDbContext}"/> in the background for the context's outbox. Needs a
        /// registered <c>DaprClient</c>.
        /// </summary>
        public IServiceCollection AddOutboxPublisher<TDbContext>(Action<OutboxPublisherOptions>? configure = null)
            where TDbContext : DbContext
        {
            collection.AddOptions<OutboxPublisherOptions>();
            if (configure != null) collection.Configure(configure);
            collection.TryAddSingleton(TimeProvider.System);
            collection.AddSingleton<OutboxPublisher<TDbContext>>();
            collection.AddHostedService(provider => provider.GetRequiredService<OutboxPublisher<TDbContext>>());
            return collection;
        }

        /// <summary>
        /// Stops the outbox publisher from running, for tests that assert the outbox row instead.
        /// </summary>
        public IServiceCollection DisableOutboxPublisher()
        {
            collection.Configure<OutboxPublisherOptions>(options => options.Enabled = false);
            return collection;
        }
    }
}
