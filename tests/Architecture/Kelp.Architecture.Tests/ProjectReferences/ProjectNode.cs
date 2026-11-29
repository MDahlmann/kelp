namespace Kelp.Architecture.Tests.ProjectReferences;

/// <summary>
/// One project in the solution: its name (the <c>.csproj</c> file name without extension) and the names of the
/// projects it references directly.
/// </summary>
public sealed record ProjectNode(string Name, IReadOnlyList<string> References);
