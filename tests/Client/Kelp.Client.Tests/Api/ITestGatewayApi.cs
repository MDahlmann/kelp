using Refit;

namespace Kelp.Client.Tests.Api;

/// <summary>A stand-in for the real gateway Refit interfaces, so the shared wiring can be tested on its own.</summary>
public interface ITestGatewayApi
{
    [Get("/api/test")]
    Task GetAsync(CancellationToken cancellationToken = default);
}
