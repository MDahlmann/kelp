using Dapr.Client;
using Kelp.Conditions.Lookup;
using Kelp.Conditions.RefitInterfaces;
using Moq;

namespace Kelp.Conditions.Tests.Lookup;

public class ConditionsLookupTests
{
    private readonly Mock<IOpenMeteoForecastApi> _openMeteo = new();
    private readonly Mock<DaprClient> _dapr = new();
    private readonly ConditionsLookup _lookup;

    public ConditionsLookupTests()
    {
        _lookup = new ConditionsLookup(_openMeteo.Object, _dapr.Object);
    }

    [Fact]
    public async Task LookupAsync_Given_RecordedTime_Then_ReturnsValuesOfTheHourContainingIt()
    {
        // Arrange
        // 10:37 at +01:00 is 09:37 UTC, so the 09:00 GMT slot holds the answer.
        var recordedAt = new DateTimeOffset(2026, 11, 27, 10, 37, 12, TimeSpan.FromHours(1));
        _openMeteo
            .Setup(api => api.GetHourlyForecastAsync(
                It.IsAny<double>(), It.IsAny<double>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Forecast(
                ("2026-11-27T08:00", 4.1, 2.0, 180, 1),
                ("2026-11-27T09:00", 5.3, 3.4, 250, 3),
                ("2026-11-27T10:00", 6.2, 4.8, 270, 61)));

        // Act
        var conditions = await _lookup.LookupAsync(55.6761, 12.5683, recordedAt, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            new ConditionsResponse(5.3, 3.4, 250, 3, new DateTimeOffset(2026, 11, 27, 9, 0, 0, TimeSpan.Zero)),
            conditions);
    }

    [Fact]
    public async Task LookupAsync_Given_CacheMiss_Then_StoresTheAnswerWithATimeToLive()
    {
        // Arrange
        var recordedAt = new DateTimeOffset(2026, 11, 27, 9, 37, 0, TimeSpan.Zero);
        _openMeteo
            .Setup(api => api.GetHourlyForecastAsync(
                It.IsAny<double>(), It.IsAny<double>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Forecast(("2026-11-27T09:00", 5.3, 3.4, 250, 3)));
        var expected = new ConditionsResponse(5.3, 3.4, 250, 3, new DateTimeOffset(2026, 11, 27, 9, 0, 0, TimeSpan.Zero));

        // Act
        await _lookup.LookupAsync(55.6761, 12.5683, recordedAt, TestContext.Current.CancellationToken);

        // Assert
        _dapr.Verify(dapr => dapr.SaveStateAsync(
            "statestore",
            It.IsAny<string>(),
            expected,
            It.IsAny<StateOptions?>(),
            It.Is<IReadOnlyDictionary<string, string>?>(metadata => metadata != null && metadata["ttlInSeconds"] == "900"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LookupAsync_Given_CacheHit_Then_ReturnsCachedAnswerWithoutCallingOpenMeteo()
    {
        // Arrange
        var cached = new ConditionsResponse(7.0, 1.5, 90, 2, new DateTimeOffset(2026, 11, 27, 9, 0, 0, TimeSpan.Zero));
        _dapr
            .Setup(dapr => dapr.GetStateAsync<ConditionsResponse>(
                "statestore", It.IsAny<string>(), It.IsAny<ConsistencyMode?>(),
                It.IsAny<IReadOnlyDictionary<string, string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cached);

        // Act
        var conditions = await _lookup.LookupAsync(
            55.6761, 12.5683, new DateTimeOffset(2026, 11, 27, 9, 37, 0, TimeSpan.Zero), TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(cached, conditions);
            _openMeteo.VerifyNoOtherCalls();
        });
    }

    [Theory]
    [InlineData(55.6761, 12.5683, 55.6759, 12.5679)]
    [InlineData(0.001, -0.001, -0.001, 0.001)]
    public async Task LookupAsync_Given_NearbyLocationsInTheSameHour_Then_UsesOneCacheKey(
        double firstLatitude, double firstLongitude, double secondLatitude, double secondLongitude)
    {
        // Arrange
        var keys = CaptureCacheKeys();

        // Act
        await _lookup.LookupAsync(firstLatitude, firstLongitude,
            new DateTimeOffset(2026, 11, 27, 9, 5, 0, TimeSpan.Zero), TestContext.Current.CancellationToken);
        await _lookup.LookupAsync(secondLatitude, secondLongitude,
            new DateTimeOffset(2026, 11, 27, 9, 55, 0, TimeSpan.Zero), TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(keys.Distinct());
    }

    [Theory]
    [InlineData(55.6761, 12.5683, 9, 55.7261, 12.5683, 9)]
    [InlineData(55.6761, 12.5683, 9, 55.6761, 12.6183, 9)]
    [InlineData(55.6761, 12.5683, 9, 55.6761, 12.5683, 10)]
    public async Task LookupAsync_Given_DistantLocationOrOtherHour_Then_UsesAnotherCacheKey(
        double firstLatitude, double firstLongitude, int firstHour, double secondLatitude, double secondLongitude, int secondHour)
    {
        // Arrange
        var keys = CaptureCacheKeys();

        // Act
        await _lookup.LookupAsync(firstLatitude, firstLongitude,
            new DateTimeOffset(2026, 11, 27, firstHour, 30, 0, TimeSpan.Zero), TestContext.Current.CancellationToken);
        await _lookup.LookupAsync(secondLatitude, secondLongitude,
            new DateTimeOffset(2026, 11, 27, secondHour, 30, 0, TimeSpan.Zero), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, keys.Distinct().Count());
    }

    public static TheoryData<Exception> FailedCalls() =>
    [
        new HttpRequestException("Connection refused"),
        new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout.", new TimeoutException()),
    ];

    [Theory]
    [MemberData(nameof(FailedCalls))]
    public async Task LookupAsync_Given_WeatherCallFails_Then_ThrowWeatherUnavailableExceptionAndCacheNothing(Exception failure)
    {
        // Arrange
        _openMeteo
            .Setup(api => api.GetHourlyForecastAsync(
                It.IsAny<double>(), It.IsAny<double>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(failure);

        // Act & Assert
        await Assert.ThrowsAsync<WeatherUnavailableException>(() => _lookup.LookupAsync(
            55.6761, 12.5683, new DateTimeOffset(2026, 11, 27, 9, 37, 0, TimeSpan.Zero), TestContext.Current.CancellationToken));
        VerifyNothingCached();
    }

    public static TheoryData<OpenMeteoForecastDTO> UnusableForecasts() =>
    [
        Forecast(),
        Forecast(("2026-11-27T10:00", 6.2, 4.8, 270, 61)),
        new OpenMeteoForecastDTO
        {
            Hourly = new OpenMeteoHourlyDTO
            {
                Time = ["2026-11-27T09:00"],
                Temperature2m = [null],
                WindSpeed10m = [3.4],
                WindDirection10m = [250],
                WeatherCode = [3],
            }
        },
    ];

    [Theory]
    [MemberData(nameof(UnusableForecasts))]
    public async Task LookupAsync_Given_NoValuesForTheHour_Then_ThrowWeatherUnavailableExceptionAndCacheNothing(OpenMeteoForecastDTO forecast)
    {
        // Arrange
        _openMeteo
            .Setup(api => api.GetHourlyForecastAsync(
                It.IsAny<double>(), It.IsAny<double>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(forecast);

        // Act & Assert
        await Assert.ThrowsAsync<WeatherUnavailableException>(() => _lookup.LookupAsync(
            55.6761, 12.5683, new DateTimeOffset(2026, 11, 27, 9, 37, 0, TimeSpan.Zero), TestContext.Current.CancellationToken));
        VerifyNothingCached();
    }

    private void VerifyNothingCached()
        => _dapr.Verify(dapr => dapr.SaveStateAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ConditionsResponse>(), It.IsAny<StateOptions?>(),
            It.IsAny<IReadOnlyDictionary<string, string>?>(), It.IsAny<CancellationToken>()), Times.Never);

    // Every lookup misses the cache and gets an answer for whichever hour it asks for. Returns the keys it reads.
    private List<string> CaptureCacheKeys()
    {
        List<string> keys = [];
        _dapr
            .Setup(dapr => dapr.GetStateAsync<ConditionsResponse>(
                "statestore", It.IsAny<string>(), It.IsAny<ConsistencyMode?>(),
                It.IsAny<IReadOnlyDictionary<string, string>?>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string key, ConsistencyMode? _, IReadOnlyDictionary<string, string>? _, CancellationToken _) => keys.Add(key))
            .ReturnsAsync((ConditionsResponse?)null!);
        _openMeteo
            .Setup(api => api.GetHourlyForecastAsync(
                It.IsAny<double>(), It.IsAny<double>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((double _, double _, DateTime startHour, DateTime _, CancellationToken _) =>
                Forecast((startHour.ToString("yyyy-MM-dd'T'HH:mm"), 5.3, 3.4, 250, 3)));
        return keys;
    }

    private static OpenMeteoForecastDTO Forecast(params (string Time, double TemperatureC, double WindSpeedMs, int WindDirectionDeg, int WeatherCode)[] slots)
        => new()
        {
            Hourly = new OpenMeteoHourlyDTO
            {
                Time = [.. slots.Select(s => s.Time)],
                Temperature2m = [.. slots.Select(s => (double?)s.TemperatureC)],
                WindSpeed10m = [.. slots.Select(s => (double?)s.WindSpeedMs)],
                WindDirection10m = [.. slots.Select(s => (int?)s.WindDirectionDeg)],
                WeatherCode = [.. slots.Select(s => (int?)s.WeatherCode)],
            }
        };
}
