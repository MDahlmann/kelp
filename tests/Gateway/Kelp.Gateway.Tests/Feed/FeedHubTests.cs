using System.Net;
using Microsoft.AspNetCore.SignalR.Client;

namespace Kelp.Gateway.Tests.Feed;

public class FeedHubTests : IClassFixture<GatewayFactory>
{
    private readonly GatewayFactory _factory;

    public FeedHubTests(GatewayFactory factory)
    {
        _factory = factory;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Negotiate_Given_NoAccessToken_Then_ReturnsStatus401()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsync("/hubs/feed/negotiate?negotiateVersion=1", null, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task StartAsync_Given_ASignalRClientWithNoAccessToken_Then_IsRefusedWith401()
    {
        // Arrange
        await using var connection = _factory.CreateFeedHubConnection(null);

        // Act & Assert
        var refused = await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync(Ct));
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
    }

    [Fact]
    public async Task StartAsync_Given_ASignalRClientWithAnAnglerIdAsAccessToken_Then_Connects()
    {
        // Arrange
        await using var connection = _factory.CreateFeedHubConnection(Guid.NewGuid().ToString());

        // Act
        await connection.StartAsync(Ct);

        // Assert
        Assert.Equal(HubConnectionState.Connected, connection.State);
    }

    [Fact]
    // The browser's WebSocket carries the token in the query string, which the long-polling client above doesn't use.
    public async Task Negotiate_Given_AnAnglerIdAsAccessToken_Then_ReturnsStatus200()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/hubs/feed/negotiate?negotiateVersion=1&access_token={Guid.NewGuid()}", null, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("not-an-angler")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Negotiate_Given_AnAccessTokenThatIsNoAnglerId_Then_ReturnsStatus401(string accessToken)
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/hubs/feed/negotiate?negotiateVersion=1&access_token={accessToken}", null, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
