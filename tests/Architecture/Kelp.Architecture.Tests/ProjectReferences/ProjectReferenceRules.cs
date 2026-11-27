namespace Kelp.Architecture.Tests.ProjectReferences;

/// <summary>
/// The project reference rules from CODING_STANDARDS.md §12 "Boundaries between services".
/// A project belongs to the service named by the second segment of its name (<c>Kelp.Trips.API.Tests</c> → Trips),
/// so a test project counts as part of the service it tests.
/// </summary>
public static class ProjectReferenceRules
{
    private const string AppHost = "AppHost";
    private const string ServiceDefaults = "ServiceDefaults";
    private const string Client = "Client";
    private const string Bff = "Bff";
    private const string Gateway = "Gateway";
    private const string ServiceDefaultsProject = "Kelp.ServiceDefaults";
    private const string ClientProject = "Kelp.Client";

    public static IReadOnlyList<string> FindViolations(IEnumerable<ProjectNode> projects)
    {
        List<string> violations = [];

        foreach (var project in projects)
        {
            foreach (var reference in project.References)
            {
                if (CrossesServiceBoundary(project.Name, reference))
                {
                    violations.Add($"{project.Name} references {reference}, which belongs to another service.");
                }
                else if (reference == ServiceDefaultsProject && IsDomainOrApplicationProject(project.Name))
                {
                    violations.Add($"{project.Name} references {reference}; Domain and Application projects never may.");
                }
            }
        }

        return violations;
    }

    private static bool CrossesServiceBoundary(string projectName, string referenceName)
    {
        var service = ServiceOf(projectName);
        var referencedService = ServiceOf(referenceName);

        if (service == referencedService) return false;
        // The AppHost (and its tests) orchestrates every service, so it sits outside them all.
        if (service == AppHost) return false;
        if (referencedService == ServiceDefaults) return false;
        if (service is Client or Bff && IsContractsProject(referenceName)) return false;
        if (service == Gateway && referenceName == ClientProject) return false;

        return true;
    }

    private static bool IsContractsProject(string projectName) => LayerOf(projectName) == "Contracts";

    private static bool IsDomainOrApplicationProject(string projectName) => LayerOf(projectName) is "Domain" or "Application";

    /// <summary>The third segment of a production project's name (<c>Kelp.Trips.Domain</c> → Domain), else null.</summary>
    private static string? LayerOf(string projectName)
    {
        var segments = projectName.Split('.');
        return segments.Length == 3 ? segments[2] : null;
    }

    private static string ServiceOf(string projectName)
    {
        var segments = projectName.Split('.');
        if (segments.Length < 2 || segments[0] != "Kelp")
            throw new ArgumentException($"Project {projectName} is not named Kelp.<Service>[...].", nameof(projectName));

        return segments[1];
    }
}
