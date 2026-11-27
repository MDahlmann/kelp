using System.Xml.Linq;

namespace Kelp.Architecture.Tests.ProjectReferences;

/// <summary>
/// Reads every project listed in <c>Kelp.slnx</c> and the <c>ProjectReference</c>s in its <c>.csproj</c>.
/// </summary>
public static class SolutionProjects
{
    private const string SolutionFileName = "Kelp.slnx";

    public static IReadOnlyList<ProjectNode> Load()
    {
        var root = FindRepositoryRoot();
        var solution = XDocument.Load(Path.Combine(root, SolutionFileName));

        return solution
            .Descendants("Project")
            .Select(project => Path.GetFullPath(Path.Combine(root, project.Attribute("Path")!.Value)))
            .Select(LoadProject)
            .ToList();
    }

    private static ProjectNode LoadProject(string projectPath)
    {
        var projectDirectory = Path.GetDirectoryName(projectPath)!;

        var references = XDocument.Load(projectPath)
            .Descendants("ProjectReference")
            .Select(reference => reference.Attribute("Include")!.Value.Replace('\\',Path.DirectorySeparatorChar))
            .Select(include => Path.GetFileNameWithoutExtension(Path.GetFullPath(Path.Combine(projectDirectory, include))))
            .ToList();

        return new ProjectNode(Path.GetFileNameWithoutExtension(projectPath), references);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            directory = directory.Parent;

        return directory?.FullName
            ?? throw new InvalidOperationException($"No {SolutionFileName} found above {AppContext.BaseDirectory}.");
    }
}
