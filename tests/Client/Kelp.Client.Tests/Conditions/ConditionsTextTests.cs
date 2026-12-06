using Kelp.Client.Conditions;

namespace Kelp.Client.Tests.Conditions;

public class ConditionsTextTests
{
    private static readonly DateTimeOffset ObservedAt = new(2026, 6, 14, 5, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, "N")]
    [InlineData(22, "N")]
    [InlineData(23, "NE")]
    [InlineData(90, "E")]
    [InlineData(180, "S")]
    [InlineData(225, "SW")]
    [InlineData(337, "NW")]
    [InlineData(338, "N")]
    [InlineData(360, "N")]
    public void CompassPoint_Given_ADirectionInDegrees_Then_ReturnsTheNearestOfEightPoints(int degrees, string expected)
    {
        // Act
        var point = ConditionsText.CompassPoint(degrees);

        // Assert
        Assert.Equal(expected, point);
    }

    [Theory]
    [InlineData(0, "Clear sky")]
    [InlineData(3, "Overcast")]
    [InlineData(45, "Fog")]
    [InlineData(61, "Slight rain")]
    [InlineData(81, "Moderate rain showers")]
    [InlineData(95, "Thunderstorm")]
    public void Weather_Given_AWmoWeatherCode_Then_ReturnsItsText(int weatherCode, string expected)
    {
        // Act
        var weather = ConditionsText.Weather(weatherCode);

        // Assert
        Assert.Equal(expected, weather);
    }

    [Fact]
    public void Weather_Given_ACodeWmoDoesNotDefine_Then_SaysTheWeatherIsUnknown()
    {
        // Act
        var weather = ConditionsText.Weather(42);

        // Assert
        Assert.Equal("Unknown weather", weather);
    }

    [Fact]
    public void Format_Given_TripConditions_Then_ReadsWeatherTemperatureAndWind()
    {
        // Arrange
        var conditions = new Kelp.Trips.Contracts.Models.TripModels.ConditionsResponse(11.4, 4.2, 225, 3, ObservedAt);

        // Act
        var text = ConditionsText.Format(conditions);

        // Assert
        Assert.Equal("Overcast · 11.4 °C · wind 4.2 m/s SW", text);
    }

    [Fact]
    public void Format_Given_FeedConditions_Then_ReadsWeatherTemperatureAndWind()
    {
        // Arrange
        var conditions = new Kelp.Feed.Contracts.Models.FeedModels.ConditionsResponse(-2, 10, 0, 71, ObservedAt);

        // Act
        var text = ConditionsText.Format(conditions);

        // Assert
        Assert.Equal("Slight snowfall · -2.0 °C · wind 10.0 m/s N", text);
    }

    [Fact]
    public void Format_Given_CatchConditions_Then_ReadsWeatherTemperatureAndWind()
    {
        // Arrange
        var conditions = new Kelp.Catches.Contracts.Models.CatchModels.ConditionsResponse(12.8, 3.6, 240, 61, ObservedAt);

        // Act
        var text = ConditionsText.Format(conditions);

        // Assert
        Assert.Equal("Slight rain · 12.8 °C · wind 3.6 m/s SW", text);
    }

    [Fact]
    public void Format_Given_NoConditions_Then_ReturnsADash()
    {
        // Act
        var text = ConditionsText.Format((Kelp.Trips.Contracts.Models.TripModels.ConditionsResponse?)null);

        // Assert
        Assert.Equal("—", text);
    }
}
