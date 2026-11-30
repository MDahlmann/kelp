using Kelp.Feed.Domain;
using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Domain.Tests.FeedEntries;

public class FeedEntryTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    [Fact]
    public void TripStarted_Given_ValidData_Then_CreatesATripStartedEntryThatOccurredWhenTheTripStarted()
    {
        // Act
        var entry = FeedEntry.TripStarted(TripId, AnglerId, "Old mill weir", StartedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotEqual(Guid.Empty, entry.Id);
            Assert.Equal(FeedEntryKind.TripStarted, entry.Kind);
            Assert.Equal(AnglerId, entry.AnglerId);
            Assert.Equal(StartedAt, entry.OccurredAt);
            Assert.Equal(TripId, entry.TripId);
            Assert.Equal("Old mill weir", entry.SpotName);
        });
    }

    [Fact]
    public void TripStarted_Given_ValidData_Then_HasNoCatchId()
    {
        // Act
        var entry = FeedEntry.TripStarted(TripId, AnglerId, "Old mill weir", StartedAt);

        // Assert
        Assert.Null(entry.CatchId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TripStarted_Given_NoSpotName_Then_HasNone(string? spotName)
    {
        // Act
        var entry = FeedEntry.TripStarted(TripId, AnglerId, spotName, StartedAt);

        // Assert
        Assert.Null(entry.SpotName);
    }

    [Fact]
    public void TripStarted_Given_EmptyTripId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => FeedEntry.TripStarted(Guid.Empty, AnglerId, null, StartedAt));
        Assert.Equal("tripId", exception.ParamName);
    }

    [Fact]
    public void TripStarted_Given_EmptyAnglerId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => FeedEntry.TripStarted(TripId, Guid.Empty, null, StartedAt));
        Assert.Equal("anglerId", exception.ParamName);
    }
}
