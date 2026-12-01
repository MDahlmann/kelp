using Kelp.Catches.Domain.Catches;

namespace Kelp.Catches.Domain.Tests.Catches;

public class LocationTests
{
    [Theory]
    [InlineData(-90, -180)]
    [InlineData(90, 180)]
    [InlineData(55.6761, 12.5683)]
    public void Constructor_Given_CoordinatesInRange_Then_KeepsThem(double latitude, double longitude)
    {
        // Act
        var location = new Location(latitude, longitude);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(latitude, location.Latitude);
            Assert.Equal(longitude, location.Longitude);
        });
    }

    [Theory]
    [InlineData(-90.1)]
    [InlineData(90.1)]
    [InlineData(double.NaN)]
    public void Constructor_Given_LatitudeOutOfRange_Then_ThrowDomainException(double latitude)
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => new Location(latitude, 12.5683));
        Assert.Equal("latitude", exception.ParamName);
    }

    [Theory]
    [InlineData(-180.1)]
    [InlineData(180.1)]
    [InlineData(double.NaN)]
    public void Constructor_Given_LongitudeOutOfRange_Then_ThrowDomainException(double longitude)
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => new Location(55.6761, longitude));
        Assert.Equal("longitude", exception.ParamName);
    }
}
