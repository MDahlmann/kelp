using Dapr;
using Microsoft.AspNetCore.Http;

namespace Kelp.ServiceDefaults.Anglers;

internal class CurrentAnglerMiddleware
{
    private readonly RequestDelegate _next;

    public CurrentAnglerMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, CurrentAngler currentAngler, IProblemDetailsService problemDetailsService)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint == null || IsSystemEndpoint(endpoint))
        {
            await _next(context);
            return;
        }

        if (!AnglerHeader.TryParse(context.Request.Headers[AnglerHeader.Name], out var anglerId))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = { Detail = $"A valid {AnglerHeader.Name} header is required." }
            });
            return;
        }

        currentAngler.Set(anglerId);
        await _next(context);
    }

    // Every Dapr subscription endpoint (it carries topic metadata) is a system endpoint, with no opt-out needed.
    private static bool IsSystemEndpoint(Endpoint endpoint)
        => endpoint.Metadata.GetMetadata<SystemEndpointMetadata>() != null
            || endpoint.Metadata.GetMetadata<ITopicMetadata>() != null;
}
