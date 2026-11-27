using Microsoft.Extensions.DependencyInjection;

namespace Kelp.ServiceDefaults.Dapr;

public static class DependencyInjection
{
    extension(IServiceCollection collection)
    {
        /// <summary>
        /// Makes Minimal API endpoints read and write JSON with <see cref="KelpJson"/>'s settings (enums as strings).
        /// </summary>
        public IServiceCollection AddKelpJson()
        {
            collection.ConfigureHttpJsonOptions(options => KelpJson.Configure(options.SerializerOptions));
            return collection;
        }

        /// <summary>
        /// Registers <c>DaprClient</c> with <see cref="KelpJson"/>'s settings, plus <c>AddKelpJson()</c>.
        /// </summary>
        public IServiceCollection AddKelpDapr()
        {
            collection.AddKelpJson();
            collection.AddDaprClient(client => client.UseJsonSerializationOptions(KelpJson.SerializerOptions));
            return collection;
        }
    }
}
