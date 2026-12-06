using Kelp.Trips.Domain.Trips;

namespace Kelp.Trips.Domain.Tests.Trips;

public class TripTests
{
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    [Fact]
    public void Start_Given_ValidData_Then_TripIsActiveWithTheGivenValues()
    {
        // Arrange
        var location = new Location(55.6761, 12.5683);

        // Act
        var trip = Trip.Start(AnglerId, "Old mill weir", location, StartedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotEqual(Guid.Empty, trip.Id);
            Assert.Equal(AnglerId, trip.AnglerId);
            Assert.Equal("Old mill weir", trip.SpotName);
            Assert.Equal(new Location(55.6761, 12.5683), trip.StartLocation);
            Assert.Equal(StartedAt, trip.StartedAt);
            Assert.Null(trip.FinishedAt);
            Assert.True(trip.IsActive);
        });
    }

    [Fact]
    public void Start_Given_NoSpotNameAndNoLocation_Then_StartsWithout()
    {
        // Act
        var trip = Trip.Start(AnglerId, null, null, StartedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Null(trip.SpotName);
            Assert.Null(trip.StartLocation);
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Start_Given_BlankSpotName_Then_HasNoSpotName(string blankSpotName)
    {
        // Act
        var trip = Trip.Start(AnglerId, blankSpotName, null, StartedAt);

        // Assert
        Assert.Null(trip.SpotName);
    }

    [Fact]
    public void Start_Given_SpotNameWithSurroundingSpaces_Then_SpotNameIsTrimmed()
    {
        // Act
        var trip = Trip.Start(AnglerId, "  The old pier ", null, StartedAt);

        // Assert
        Assert.Equal("The old pier", trip.SpotName);
    }

    [Fact]
    public void Start_Given_SpotNameAtTheMaximumLength_Then_KeepsIt()
    {
        // Arrange
        var spotName = new string('a', Trip.SpotNameMaxLength);

        // Act
        var trip = Trip.Start(AnglerId, spotName, null, StartedAt);

        // Assert
        Assert.Equal(spotName, trip.SpotName);
    }

    [Fact]
    public void Start_Given_SpotNameLongerThanTheMaximum_Then_ThrowDomainException()
    {
        // Arrange
        var spotName = new string('a', Trip.SpotNameMaxLength + 1);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => Trip.Start(AnglerId, spotName, null, StartedAt));
        Assert.Equal("spotName", exception.ParamName);
    }

    [Fact]
    public void Start_Given_EmptyAnglerId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => Trip.Start(Guid.Empty, null, null, StartedAt));
        Assert.Equal("anglerId", exception.ParamName);
    }

    [Fact]
    public void Start_Given_ValidData_Then_HasNoCatches()
    {
        // Act
        var trip = Trip.Start(AnglerId, null, null, StartedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Empty(trip.CountedCatches);
            Assert.Equal(0, trip.CatchCount);
        });
    }

    [Fact]
    public void CountCatch_Given_ANewCatch_Then_CountsItAgainstTheTrip()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);
        var catchId = Guid.NewGuid();

        // Act
        var counted = trip.CountCatch(catchId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.True(counted);
            Assert.Equal(1, trip.CatchCount);
            Assert.Equal([new CountedCatch(trip.Id, catchId)], trip.CountedCatches);
        });
    }

    [Fact]
    public void CountCatch_Given_TwoDifferentCatches_Then_CountsBoth()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);
        trip.CountCatch(Guid.NewGuid());

        // Act
        trip.CountCatch(Guid.NewGuid());

        // Assert
        Assert.Equal(2, trip.CatchCount);
    }

    [Fact]
    public void CountCatch_Given_ACatchAlreadyCounted_Then_CountsItOnlyOnce()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);
        var catchId = Guid.NewGuid();
        trip.CountCatch(catchId);

        // Act
        var counted = trip.CountCatch(catchId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.False(counted);
            Assert.Equal(1, trip.CatchCount);
        });
    }

    [Fact]
    public void CountCatch_Given_EmptyCatchId_Then_ThrowDomainException()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => trip.CountCatch(Guid.Empty));
        Assert.Equal("catchId", exception.ParamName);
    }

    [Fact]
    public void Finish_Given_AnActiveTrip_Then_IsFinishedAtTheGivenTime()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);
        var finishedAt = new DateTimeOffset(2026, 6, 14, 9, 47, 5, TimeSpan.Zero);

        // Act
        var finished = trip.Finish(finishedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.True(finished);
            Assert.Equal(finishedAt, trip.FinishedAt);
            Assert.False(trip.IsActive);
        });
    }

    [Fact]
    public void Finish_Given_AFinishedTrip_Then_ReturnsFalseAndKeepsTheFirstFinishTime()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);
        var firstFinish = new DateTimeOffset(2026, 6, 14, 9, 47, 5, TimeSpan.Zero);
        trip.Finish(firstFinish);

        // Act
        var finished = trip.Finish(firstFinish.AddMinutes(10));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.False(finished);
            Assert.Equal(firstFinish, trip.FinishedAt);
        });
    }

    [Fact]
    public void Finish_Given_ATimeBeforeTheStart_Then_ThrowDomainException()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => trip.Finish(StartedAt.AddSeconds(-1)));
        Assert.Equal("finishedAt", exception.ParamName);
    }

    [Fact]
    public void Finish_Given_TheStartTime_Then_FinishesTheTrip()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);

        // Act
        var finished = trip.Finish(StartedAt);

        // Assert
        Assert.True(finished);
    }

    [Fact]
    public void RecordConditions_Given_ATripWithAStartLocation_Then_HasThemAndNeedsNoMore()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, new Location(55.6761, 12.5683), StartedAt);
        var conditions = new Conditions(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero));

        // Act
        trip.RecordConditions(conditions);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(conditions, trip.Conditions);
            Assert.False(trip.NeedsConditions);
        });
    }

    [Fact]
    public void RecordConditions_Given_ConditionsAlready_Then_ThrowDomainExceptionAndKeepsTheFirst()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, new Location(55.6761, 12.5683), StartedAt);
        var first = new Conditions(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero));
        trip.RecordConditions(first);

        // Act & Assert
        Assert.Throws<DomainException>(() => trip.RecordConditions(first with { TemperatureC = 20 }));
        Assert.Equal(first, trip.Conditions);
    }

    [Fact]
    public void RecordConditions_Given_NoStartLocation_Then_ThrowDomainException()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);

        // Act & Assert
        Assert.Throws<DomainException>(() => trip.RecordConditions(
            new Conditions(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero))));
    }
}
