using Kelp.Catches.Domain.Catches;

namespace Kelp.Catches.Domain.Tests.Catches;

public class CatchTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset LoggedAt = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);
    private static readonly Conditions Captured = new(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Log_Given_EveryField_Then_KeepsThemAll()
    {
        // Act
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.RainbowTrout, 54.5m, 1.85m, "The deep bend",
            "Took a green streamer", new Location(55.6761, 12.5683), LoggedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.NotEqual(Guid.Empty, loggedCatch.Id);
            Assert.Equal(TripId, loggedCatch.TripId);
            Assert.Equal(AnglerId, loggedCatch.AnglerId);
            Assert.Equal(Species.RainbowTrout, loggedCatch.Species);
            Assert.Equal(54.5m, loggedCatch.LengthCm);
            Assert.Equal(1.85m, loggedCatch.WeightKg);
            Assert.Equal("The deep bend", loggedCatch.SpotName);
            Assert.Equal("Took a green streamer", loggedCatch.Note);
            Assert.Equal(new Location(55.6761, 12.5683), loggedCatch.Location);
            Assert.Equal(LoggedAt, loggedCatch.LoggedAt);
        });
    }

    [Fact]
    public void Log_Given_OnlyASpecies_Then_HasNothingElse()
    {
        // Act
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.Pike, null, null, null, null, null, LoggedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(Species.Pike, loggedCatch.Species);
            Assert.Null(loggedCatch.LengthCm);
            Assert.Null(loggedCatch.WeightKg);
            Assert.Null(loggedCatch.SpotName);
            Assert.Null(loggedCatch.Note);
            Assert.Null(loggedCatch.Location);
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Log_Given_BlankSpotNameAndNote_Then_HasNeither(string blank)
    {
        // Act
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.Pike, null, null, blank, blank, null, LoggedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Null(loggedCatch.SpotName);
            Assert.Null(loggedCatch.Note);
        });
    }

    [Fact]
    public void Log_Given_SpotNameAndNoteWithSurroundingSpaces_Then_TrimsThem()
    {
        // Act
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.Pike, null, null, "  Reed bed ", " On a spinner  ", null, LoggedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal("Reed bed", loggedCatch.SpotName);
            Assert.Equal("On a spinner", loggedCatch.Note);
        });
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3.5")]
    public void Log_Given_LengthNotAboveZero_Then_ThrowDomainException(string length)
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            Catch.Log(TripId, AnglerId, Species.Pike, decimal.Parse(length), null, null, null, null, LoggedAt));
        Assert.Equal("lengthCm", exception.ParamName);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.2")]
    public void Log_Given_WeightNotAboveZero_Then_ThrowDomainException(string weight)
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            Catch.Log(TripId, AnglerId, Species.Pike, null, decimal.Parse(weight), null, null, null, LoggedAt));
        Assert.Equal("weightKg", exception.ParamName);
    }

    [Fact]
    public void Log_Given_SpotNameAtTheMaximumLength_Then_KeepsIt()
    {
        // Arrange
        var spotName = new string('a', Catch.SpotNameMaxLength);

        // Act
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.Pike, null, null, spotName, null, null, LoggedAt);

        // Assert
        Assert.Equal(spotName, loggedCatch.SpotName);
    }

    [Fact]
    public void Log_Given_SpotNameLongerThanTheMaximum_Then_ThrowDomainException()
    {
        // Arrange
        var spotName = new string('a', Catch.SpotNameMaxLength + 1);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            Catch.Log(TripId, AnglerId, Species.Pike, null, null, spotName, null, null, LoggedAt));
        Assert.Equal("spotName", exception.ParamName);
    }

    [Fact]
    public void Log_Given_NoteLongerThanTheMaximum_Then_ThrowDomainException()
    {
        // Arrange
        var note = new string('a', Catch.NoteMaxLength + 1);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            Catch.Log(TripId, AnglerId, Species.Pike, null, null, null, note, null, LoggedAt));
        Assert.Equal("note", exception.ParamName);
    }

    [Fact]
    public void Log_Given_EmptyTripId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            Catch.Log(Guid.Empty, AnglerId, Species.Pike, null, null, null, null, null, LoggedAt));
        Assert.Equal("tripId", exception.ParamName);
    }

    [Fact]
    public void Log_Given_EmptyAnglerId_Then_ThrowDomainException()
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            Catch.Log(TripId, Guid.Empty, Species.Pike, null, null, null, null, null, LoggedAt));
        Assert.Equal("anglerId", exception.ParamName);
    }

    [Fact]
    public void RecordConditions_Given_ACatchWithALocation_Then_HasThemAndNeedsNoMore()
    {
        // Arrange
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.Pike, null, null, null, null, new Location(55.6761, 12.5683), LoggedAt);

        // Act
        loggedCatch.RecordConditions(Captured);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(Captured, loggedCatch.Conditions);
            Assert.False(loggedCatch.NeedsConditions);
        });
    }

    [Fact]
    public void RecordConditions_Given_ConditionsAlready_Then_ThrowDomainExceptionAndKeepsTheFirst()
    {
        // Arrange
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.Pike, null, null, null, null, new Location(55.6761, 12.5683), LoggedAt);
        loggedCatch.RecordConditions(Captured);

        // Act & Assert
        Assert.Throws<DomainException>(() => loggedCatch.RecordConditions(Captured with { TemperatureC = 20 }));
        Assert.Equal(Captured, loggedCatch.Conditions);
    }

    [Fact]
    public void RecordConditions_Given_NoLocation_Then_ThrowDomainException()
    {
        // Arrange
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.Pike, null, null, null, null, null, LoggedAt);

        // Act & Assert
        Assert.Throws<DomainException>(() => loggedCatch.RecordConditions(Captured));
    }

    [Fact]
    public void NeedsConditions_Given_ANewCatchWithALocation_Then_IsTrue()
    {
        // Act
        var loggedCatch = Catch.Log(TripId, AnglerId, Species.Pike, null, null, null, null, new Location(55.6761, 12.5683), LoggedAt);

        // Assert
        Assert.True(loggedCatch.NeedsConditions);
    }
}
