using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Kelp.ServiceDefaults.Problems;

internal class KelpExceptionHandler : IExceptionHandler
{
    private readonly ExceptionStatusMap _map;
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<KelpExceptionHandler> _logger;

    public KelpExceptionHandler(
        ExceptionStatusMap map,
        IProblemDetailsService problemDetailsService,
        ILogger<KelpExceptionHandler> logger)
    {
        _map = map;
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var mappedStatusCode = _map.FindStatusCode(exception);
        if (mappedStatusCode == null)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = mappedStatusCode ?? StatusCodes.Status500InternalServerError;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            // An unmapped exception never leaks its message.
            ProblemDetails = { Detail = mappedStatusCode == null ? null : exception.Message }
        });
    }
}
