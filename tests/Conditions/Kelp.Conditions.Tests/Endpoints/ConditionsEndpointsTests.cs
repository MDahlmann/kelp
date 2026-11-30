using System.Net;
using System.Net.Http.Json;
using Kelp.Conditions.Lookup;
using Kelp.Conditions.RefitInterfaces;
using Moq;

namespace Kelp.Conditions.Tests.Endpoints;

public class ConditionsEndpointsTests : IClassFixture<ConditionsApiFactory>
{
    private const string LookupUrl = "/api/conditions?latitude=55.6761&longitude=12.5683&recordedAt=2026-11-27T09:37:00Z";

    private readonly ConditionsApiFactory _factory;
    private readonly HttpClient _client;

    public ConditionsEndpointsTests(ConditionsApiFactory factory)
    {
        _factory = factory;
        _factory.OpenMeteo.Reset();
        _factory.Dapr.Reset();
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetConditions_Given_NoAnglerHeader_Then_ReturnsConditionsOfTheHour()
    {
        // Arrange
        _factory.OpenMeteo
            .Setup(api => api.GetHourlyForecastAsync(
                It.IsAny<double>(), It.IsAny<double>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OpenMeteoForecastDTO
            {
                Hourly = new OpenMeteoHourlyDTO
                {
                    Time = ["2026-11-27T09:00"],
                    Temperature2m = [5.3],
                    WindSpeed10m = [3.4],
                    WindDirection10m = [250],
                    WeatherCode = [3],
                }
            });

        // Act
        var response = await _client.GetAsync(LookupUrl, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var conditions = await response.Content.ReadFromJsonAsync<ConditionsResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(
            new ConditionsResponse(5.3, 3.4, 250, 3, new DateTimeOffset(2026, 11, 27, 9, 0, 0, TimeSpan.Zero)),
            conditions);
    }

    [Fact]
    public async Task GetConditions_Given_WeatherCallFails_Then_ReturnsStatus503()
    {
        // Arrange
        _factory.OpenMeteo
            .Setup(api => api.GetHourlyForecastAsync(
                It.IsAny<double>(), It.IsAny<double>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        // Act
        var response = await _client.GetAsync(LookupUrl, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
