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
            .Select(project => (string?)project.Attribute("Path")
                ?? throw new InvalidOperationException($"A <Project> in {SolutionFileName} has no Path."))
            .Select(path => Path.GetFullPath(Path.Combine(root, path)))
            .Select(LoadProject)
            .ToList();
    }

    private static ProjectNode LoadProject(string projectPath)
    {
        var projectDirectory = Path.GetDirectoryName(projectPath)
            ?? throw new InvalidOperationException($"{projectPath} has no directory.");

        // Only Include adds a reference; Update and Remove items are skipped.
        var references = XDocument.Load(projectPath)
            .Descendants("ProjectReference")
            .Select(reference => (string?)reference.Attribute("Include"))
            .OfType<string>()
            .Select(include => include.Replace('\\', Path.DirectorySeparatorChar))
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
