using Kelp.Feed.Domain;
using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Domain.Tests.FeedEntries;

public class FeedEntryTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly Guid CatchId = Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e");
    private static readonly DateTimeOffset LoggedAt = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);
    private static readonly DateTimeOffset FinishedAt = new(2026, 6, 14, 9, 47, 5, TimeSpan.Zero);
    private static readonly Conditions Captured = new(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero));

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

    [Fact]
    public void CatchLogged_Given_ValidData_Then_CreatesACatchLoggedEntryThatOccurredWhenTheCatchWasLogged()
    {
        // Act
        var entry = FeedEntry.CatchLogged(CatchId, TripId, AnglerId, "Pike", 54.5m, 1.85m, "Reed bed", LoggedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotEqual(Guid.Empty, entry.Id);
            Assert.Equal(FeedEntryKind.CatchLogged, entry.Kind);
            Assert.Equal(AnglerId, entry.AnglerId);
            Assert.Equal(LoggedAt, entry.OccurredAt);
            Assert.Equal(TripId, entry.TripId);
            Assert.Equal(CatchId, entry.CatchId);
            Assert.Equal("Reed bed", entry.SpotName);
            Assert.Equal("Pike", entry.Species);
            Assert.Equal(54.5m, entry.LengthCm);
            Assert.Equal(1.85m, entry.WeightKg);
        });
    }

    [Fact]
    public void CatchLogged_Given_NoLengthWeightOrSpotName_Then_HasNone()
    {
        // Act
        var entry = FeedEntry.CatchLogged(CatchId, TripId, AnglerId, "Pike", null, null, "  ", LoggedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Null(entry.LengthCm);
            Assert.Null(entry.WeightKg);
            Assert.Null(entry.SpotName);
        });
    }

    [Fact]
    public void TripStarted_Given_ValidData_Then_HasNoCatchFields()
    {
        // Act
        var entry = FeedEntry.TripStarted(TripId, AnglerId, "Old mill weir", StartedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Null(entry.Species);
            Assert.Null(entry.LengthCm);
            Assert.Null(entry.WeightKg);
        });
    }

    [Fact]
    public void CatchLogged_Given_EmptyCatchId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => FeedEntry.CatchLogged(Guid.Empty, TripId, AnglerId, "Pike", null, null, null, LoggedAt));
        Assert.Equal("catchId", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CatchLogged_Given_NoSpecies_Then_ThrowDomainException(string species)
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => FeedEntry.CatchLogged(CatchId, TripId, AnglerId, species, null, null, null, LoggedAt));
        Assert.Equal("species", exception.ParamName);
    }

    [Fact]
    public void CatchLogged_Given_EmptyTripId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => FeedEntry.CatchLogged(CatchId, Guid.Empty, AnglerId, "Pike", null, null, null, LoggedAt));
        Assert.Equal("tripId", exception.ParamName);
    }

    [Fact]
    public void TripFinished_Given_ValidData_Then_CreatesATripFinishedEntryThatOccurredWhenTheTripFinished()
    {
        // Act
        var entry = FeedEntry.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, 3);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotEqual(Guid.Empty, entry.Id);
            Assert.Equal(FeedEntryKind.TripFinished, entry.Kind);
            Assert.Equal(AnglerId, entry.AnglerId);
            Assert.Equal(FinishedAt, entry.OccurredAt);
            Assert.Equal(TripId, entry.TripId);
            Assert.Equal(StartedAt, entry.StartedAt);
            Assert.Equal(FinishedAt, entry.FinishedAt);
            Assert.Equal(3, entry.CatchCount);
        });
    }

    [Fact]
    public void TripFinished_Given_ValidData_Then_HasNoCatchOrSpotFields()
    {
        // Act
        var entry = FeedEntry.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, 3);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Null(entry.CatchId);
            Assert.Null(entry.SpotName);
            Assert.Null(entry.Species);
            Assert.Null(entry.LengthCm);
            Assert.Null(entry.WeightKg);
        });
    }

    [Fact]
    public void TripStarted_Given_ValidData_Then_HasNoTripFinishedFields()
    {
        // Act
        var entry = FeedEntry.TripStarted(TripId, AnglerId, "Old mill weir", StartedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Null(entry.StartedAt);
            Assert.Null(entry.FinishedAt);
            Assert.Null(entry.CatchCount);
        });
    }

    [Fact]
    public void TripFinished_Given_NoCatches_Then_HasACatchCountOfZero()
    {
        // Act
        var entry = FeedEntry.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, 0);

        // Assert
        Assert.Equal(0, entry.CatchCount);
    }

    [Fact]
    public void TripFinished_Given_ANegativeCatchCount_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => FeedEntry.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, -1));
        Assert.Equal("catchCount", exception.ParamName);
    }

    [Fact]
    public void TripFinished_Given_FinishedBeforeItStarted_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => FeedEntry.TripFinished(TripId, AnglerId, FinishedAt, StartedAt, 3));
        Assert.Equal("finishedAt", exception.ParamName);
    }

    [Fact]
    public void TripFinished_Given_EmptyTripId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => FeedEntry.TripFinished(Guid.Empty, AnglerId, StartedAt, FinishedAt, 3));
        Assert.Equal("tripId", exception.ParamName);
    }

    [Fact]
    public void ApplyConditions_Given_ATripStartedEntry_Then_ItHasThem()
    {
        // Arrange
        var entry = FeedEntry.TripStarted(TripId, AnglerId, "Old mill weir", StartedAt);

        // Act
        entry.ApplyConditions(Captured);

        // Assert
        Assert.Equal(Captured, entry.Conditions);
    }

    [Fact]
    public void ApplyConditions_Given_ConditionsAlready_Then_OverwritesThem()
    {
        // Arrange
        var entry = FeedEntry.TripStarted(TripId, AnglerId, "Old mill weir", StartedAt);
        entry.ApplyConditions(new Conditions(9.0, 1.0, 90, 0, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero)));

        // Act
        entry.ApplyConditions(Captured);

        // Assert
        Assert.Equal(Captured, entry.Conditions);
    }

    [Fact]
    public void ApplyConditions_Given_ATripFinishedEntry_Then_ThrowDomainException()
    {
        // Arrange
        var entry = FeedEntry.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, 2);

        // Act & Assert
        Assert.Throws<DomainException>(() => entry.ApplyConditions(Captured));
    }
}
