using Microsoft.Extensions.DependencyInjection;

namespace Kelp.ServiceDefaults.Problems;

public static class DependencyInjection
{
    extension(IServiceCollection collection)
    {
        /// <summary>
        /// Registers the shared exception handler with ProblemDetails. Each service maps its own exception types, e.g.
        /// <c>AddKelpProblemDetails(map => map.Add&lt;DomainException&gt;(400).Add&lt;ForbiddenException&gt;(403))</c>.
        /// The app must call <c>UseExceptionHandler()</c>.
        /// </summary>
        public IServiceCollection AddKelpProblemDetails(Action<ExceptionStatusMap>? configure = null)
        {
            var map = new ExceptionStatusMap();
            configure?.Invoke(map);

            collection.AddProblemDetails();
            collection.AddSingleton(map);
            collection.AddExceptionHandler<KelpExceptionHandler>();
            return collection;
        }
    }
}
