namespace Kelp.Architecture.Tests.ProjectReferences;

/// <summary>
/// The project reference rules from CODING_STANDARDS.md §12 "Boundaries between services", and §2's dependency
/// rules between the layers of one service.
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
                else if (reference == ServiceDefaultsProject && MustNotReferenceServiceDefaults(project.Name))
                {
                    violations.Add($"{project.Name} references {reference}; Domain, Application, Contracts and the Client never may.");
                }
                else if (BreaksLayerRule(project.Name, reference))
                {
                    violations.Add($"{project.Name} references {reference}, which its layer may not depend on (§2).");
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

    /// <summary>
    /// The §2 dependency rules inside a layered service, with <c>Contracts</c> in place of <c>Shared</c> (§12).
    /// </summary>
    private static readonly Dictionary<string, string[]> AllowedLayerReferences = new()
    {
        ["Contracts"] = [],
        ["Domain"] = ["Contracts"],
        ["Application"] = ["Domain", "Contracts"],
        ["Infrastructure"] = ["Application", "Domain", "Contracts"],
        ["API"] = ["Application", "Domain", "Infrastructure", "Contracts"],
    };

    /// <summary>
    /// True when a production layer references a layer of its own service that §2 forbids. Test projects and
    /// unlayered projects (<c>Kelp.Conditions</c>, <c>Kelp.Bff</c>) have no layer, so the rule skips them.
    /// </summary>
    private static bool BreaksLayerRule(string projectName, string referenceName)
    {
        if (ServiceOf(projectName) != ServiceOf(referenceName)) return false;
        if (LayerOf(projectName) is not { } layer || !AllowedLayerReferences.TryGetValue(layer, out var allowed)) return false;
        if (LayerOf(referenceName) is not { } referencedLayer) return false;

        return !allowed.Contains(referencedLayer);
    }

    private static bool IsContractsProject(string projectName) => LayerOf(projectName) == "Contracts";

    /// <summary>
    /// In a layered service only API and Infrastructure use the server plumbing. Contracts and the Client run in the
    /// browser (Contracts through the Client), so they never do. Conditions, Bff and Gateway are hosts, so they may.
    /// </summary>
    private static bool MustNotReferenceServiceDefaults(string projectName)
        => projectName == ClientProject || LayerOf(projectName) is "Domain" or "Application" or "Contracts";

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
