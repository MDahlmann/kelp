namespace Kelp.Architecture.Tests.ProjectReferences;

public class ProjectReferenceRulesTests
{
    [Fact]
    public void FindViolations_Given_ServiceReferencesAnotherServicesContracts_Then_NamesBothProjects()
    {
        // Arrange
        var projects = new[] { new ProjectNode("Kelp.Catches.Application", ["Kelp.Trips.Contracts"]) };

        // Act
        var violations = ProjectReferenceRules.FindViolations(projects);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Multiple(() =>
        {
            Assert.Contains("Kelp.Catches.Application", violation);
            Assert.Contains("Kelp.Trips.Contracts", violation);
        });
    }

    [Theory]
    [InlineData("Kelp.Trips.API", "Kelp.Trips.Domain")]
    [InlineData("Kelp.Trips.API", "Kelp.Trips.Infrastructure")]
    [InlineData("Kelp.Trips.Infrastructure", "Kelp.Trips.Application")]
    [InlineData("Kelp.Catches.Application", "Kelp.Catches.Domain")]
    [InlineData("Kelp.Catches.Application", "Kelp.Catches.Contracts")]
    [InlineData("Kelp.Feed.Domain", "Kelp.Feed.Contracts")]
    [InlineData("Kelp.Trips.API.Tests", "Kelp.Trips.API")]
    [InlineData("Kelp.Client", "Kelp.Trips.Contracts")]
    [InlineData("Kelp.Bff", "Kelp.Catches.Contracts")]
    [InlineData("Kelp.Gateway", "Kelp.Client")]
    [InlineData("Kelp.AppHost", "Kelp.Feed.API")]
    [InlineData("Kelp.AppHost.Tests", "Kelp.AppHost")]
    [InlineData("Kelp.Trips.API", "Kelp.ServiceDefaults")]
    [InlineData("Kelp.Feed.Infrastructure", "Kelp.ServiceDefaults")]
    [InlineData("Kelp.Conditions", "Kelp.ServiceDefaults")]
    [InlineData("Kelp.Bff", "Kelp.ServiceDefaults")]
    [InlineData("Kelp.Gateway", "Kelp.ServiceDefaults")]
    [InlineData("Kelp.Client.Tests", "Kelp.ServiceDefaults")]
    public void FindViolations_Given_AllowedReference_Then_FindsNone(string projectName, string referenceName)
    {
        // Arrange
        var projects = new[] { new ProjectNode(projectName, [referenceName]) };

        // Act
        var violations = ProjectReferenceRules.FindViolations(projects);

        // Assert
        Assert.Empty(violations);
    }

    [Theory]
    [InlineData("Kelp.Client", "Kelp.Trips.API")]
    [InlineData("Kelp.Bff", "Kelp.Catches.Application")]
    [InlineData("Kelp.Gateway", "Kelp.Feed.Contracts")]
    [InlineData("Kelp.Trips.API", "Kelp.Client")]
    [InlineData("Kelp.Feed.API.Tests", "Kelp.Trips.Contracts")]
    public void FindViolations_Given_ReferenceOutsideTheExceptions_Then_FindsOne(string projectName, string referenceName)
    {
        // Arrange
        var projects = new[] { new ProjectNode(projectName, [referenceName]) };

        // Act
        var violations = ProjectReferenceRules.FindViolations(projects);

        // Assert
        Assert.Single(violations);
    }

    [Theory]
    [InlineData("Kelp.Trips.Domain", "Kelp.Trips.Application")]
    [InlineData("Kelp.Trips.Domain", "Kelp.Trips.Infrastructure")]
    [InlineData("Kelp.Catches.Domain", "Kelp.Catches.API")]
    [InlineData("Kelp.Catches.Application", "Kelp.Catches.Infrastructure")]
    [InlineData("Kelp.Feed.Application", "Kelp.Feed.API")]
    [InlineData("Kelp.Feed.Infrastructure", "Kelp.Feed.API")]
    [InlineData("Kelp.Trips.Contracts", "Kelp.Trips.Domain")]
    public void FindViolations_Given_LayerReferencesALayerItMustNot_Then_NamesBothProjects(string projectName, string referenceName)
    {
        // Arrange
        var projects = new[] { new ProjectNode(projectName, [referenceName]) };

        // Act
        var violations = ProjectReferenceRules.FindViolations(projects);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Multiple(() =>
        {
            Assert.Contains(projectName, violation);
            Assert.Contains(referenceName, violation);
        });
    }

    [Fact]
    public void FindViolations_Given_ProjectNotNamedAfterAService_Then_ThrowArgumentException()
    {
        // Arrange
        var projects = new[] { new ProjectNode("Tools", ["Kelp.Trips.Domain"]) };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => ProjectReferenceRules.FindViolations(projects));
    }

    [Theory]
    [InlineData("Kelp.Trips.Domain")]
    [InlineData("Kelp.Catches.Application")]
    [InlineData("Kelp.Feed.Contracts")]
    [InlineData("Kelp.Client")]
    public void FindViolations_Given_ProjectThatMustNotReferenceServiceDefaultsReferencesIt_Then_NamesBothProjects(string projectName)
    {
        // Arrange
        var projects = new[] { new ProjectNode(projectName, ["Kelp.ServiceDefaults"]) };

        // Act
        var violations = ProjectReferenceRules.FindViolations(projects);

        // Assert
        var violation = Assert.Single(violations);
        Assert.Multiple(() =>
        {
            Assert.Contains(projectName, violation);
            Assert.Contains("Kelp.ServiceDefaults", violation);
        });
    }
}
