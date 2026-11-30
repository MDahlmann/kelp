using Kelp.Client.Anglers;
using Kelp.Client.Tests.Browser;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Client.Tests.Api;

public class AnglerIdHeaderHandlerTests
{
    private static readonly AnglerViewModel Jonas = new(Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13"), "Jonas");

    private readonly RecordingHttpHandler _network = new();
    private readonly SelectedAnglerState _selectedAngler = new(new InMemoryBrowserStorage(), new AnglerDirectory([Jonas]));

    [Fact]
    public async Task SendAsync_Given_AnAnglerIsSelected_Then_RequestCarriesTheirIdInXAnglerId()
    {
        // Arrange
        await _selectedAngler.SelectAsync(Jonas);
        var api = BuildApi();

        // Act
        await api.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotNull(_network.LastRequest);
            Assert.True(_network.LastRequest!.Headers.TryGetValues("X-Angler-Id", out var values));
            Assert.Equal(["5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13"], values);
        });
    }

    [Fact]
    public async Task SendAsync_Given_AnglerWasChangedAfterTheClientWasBuilt_Then_RequestCarriesTheNewAnglersId()
    {
        // Arrange
        var sofie = new AnglerViewModel(Guid.Parse("0e7d4a91-3c52-4b8e-a6f0-91d2b7c3e845"), "Sofie");
        await _selectedAngler.SelectAsync(Jonas);
        var api = BuildApi();
        await api.GetAsync(TestContext.Current.CancellationToken);
        await _selectedAngler.SelectAsync(sofie);

        // Act
        await api.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["0e7d4a91-3c52-4b8e-a6f0-91d2b7c3e845"], _network.LastRequest!.Headers.GetValues("X-Angler-Id"));
    }

    [Fact]
    public async Task SendAsync_Given_NoAnglerIsSelected_Then_RequestHasNoXAnglerId()
    {
        // Arrange
        var api = BuildApi();

        // Act
        await api.GetAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(_network.LastRequest!.Headers.Contains("X-Angler-Id"));
    }

    private ITestGatewayApi BuildApi()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_selectedAngler);
        services.AddGatewayApi<ITestGatewayApi>(new Uri("https://kelp.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => _network);

        return services.BuildServiceProvider().GetRequiredService<ITestGatewayApi>();
    }
}
