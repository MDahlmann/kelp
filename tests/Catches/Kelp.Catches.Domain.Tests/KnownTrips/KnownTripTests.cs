using Kelp.Catches.Domain.KnownTrips;

namespace Kelp.Catches.Domain.Tests.KnownTrips;

public class KnownTripTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");

    [Fact]
    public void Started_Given_ValidData_Then_IsAnActiveTripOfThatAngler()
    {
        // Act
        var knownTrip = KnownTrip.Started(TripId, AnglerId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(TripId, knownTrip.TripId);
            Assert.Equal(AnglerId, knownTrip.AnglerId);
            Assert.True(knownTrip.IsActive);
        });
    }

    [Fact]
    public void Finish_Given_AnActiveTrip_Then_IsNoLongerActive()
    {
        // Arrange
        var knownTrip = KnownTrip.Started(TripId, AnglerId);

        // Act
        knownTrip.Finish();

        // Assert
        Assert.False(knownTrip.IsActive);
    }

    [Fact]
    public void Started_Given_EmptyTripId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => KnownTrip.Started(Guid.Empty, AnglerId));
        Assert.Equal("tripId", exception.ParamName);
    }

    [Fact]
    public void Started_Given_EmptyAnglerId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => KnownTrip.Started(TripId, Guid.Empty));
        Assert.Equal("anglerId", exception.ParamName);
    }

    [Fact]
    public void Finished_Given_ValidData_Then_IsAFinishedTripOfThatAngler()
    {
        // Act
        var knownTrip = KnownTrip.Finished(TripId, AnglerId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(TripId, knownTrip.TripId);
            Assert.Equal(AnglerId, knownTrip.AnglerId);
            Assert.False(knownTrip.IsActive);
        });
    }

    [Fact]
    public void Finish_Given_AFinishedTrip_Then_StaysFinished()
    {
        // Arrange
        var knownTrip = KnownTrip.Finished(TripId, AnglerId);

        // Act
        knownTrip.Finish();

        // Assert
        Assert.False(knownTrip.IsActive);
    }

    [Fact]
    public void Finished_Given_EmptyTripId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => KnownTrip.Finished(Guid.Empty, AnglerId));
        Assert.Equal("tripId", exception.ParamName);
    }

    [Fact]
    public void Finished_Given_EmptyAnglerId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => KnownTrip.Finished(TripId, Guid.Empty));
        Assert.Equal("anglerId", exception.ParamName);
    }
}
