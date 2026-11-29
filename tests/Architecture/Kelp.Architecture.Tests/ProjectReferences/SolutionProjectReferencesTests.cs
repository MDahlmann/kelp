namespace Kelp.Architecture.Tests.ProjectReferences;

public class SolutionProjectReferencesTests
{
    [Fact]
    public void FindViolations_Given_CurrentSolution_Then_FindsNone()
    {
        // Arrange
        var projects = SolutionProjects.Load();

        // Act
        var violations = ProjectReferenceRules.FindViolations(projects);

        // Assert
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Load_Given_CurrentSolution_Then_ReadsProjectReferences()
    {
        // Arrange
        // The current Kelp.slnx on disk.

        // Act
        var projects = SolutionProjects.Load();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Contains("Kelp.Trips.Contracts", projects.Single(p => p.Name == "Kelp.Bff").References);
            Assert.Contains("Kelp.Client", projects.Single(p => p.Name == "Kelp.Gateway").References);
            Assert.Contains(projects, p => p.Name == "Kelp.Architecture.Tests");
        });
    }
}
