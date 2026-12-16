namespace AIEngineeringPatterns.Tests.Architecture;

public sealed class ProjectBoundaryTests
{
    private const string Prefix = "AIEngineeringPatterns.";

    [Fact]
    public void DirectProjectDependenciesMatchTheApprovedLayers()
    {
        (string Project, string[] References)[] approved =
        [
            ("Core", []),
            ("Patterns", ["Core"]),
            ("Providers", ["Core"]),
            ("Mcp.Server", ["Patterns"]),
            ("Mcp.Client", ["Mcp.Server"]),
            ("Console", ["Core", "Mcp.Client", "Patterns", "Providers"]),
            ("Tests", ["Console", "Providers"])
        ];
        var directory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Projects");
        var projects = Directory.EnumerateFiles(directory, "*.csproj")
            .ToDictionary(file => Path.GetFileNameWithoutExtension(file), XDocument.Load, StringComparer.Ordinal);

        Assert.Equal(approved.Select(entry => Prefix + entry.Project).Order(StringComparer.Ordinal),
            projects.Keys.Order(StringComparer.Ordinal));
        foreach (var (project, references) in approved)
        {
            var actual = projects[Prefix + project].Descendants("ProjectReference")
                .Select(reference => RequiredInclude(reference).Replace('\\', '/'))
                .Select(Path.GetFileNameWithoutExtension);
            Assert.Equal(references.Select(reference => Prefix + reference).Order(StringComparer.Ordinal),
                actual.Order(StringComparer.Ordinal));
        }

        Assert.Empty(projects[Prefix + "Core"].Descendants("PackageReference"));
        Assert.Empty(projects[Prefix + "Core"].Descendants("Reference"));
    }

    private static string RequiredInclude(XElement reference) => reference.Attribute("Include")?.Value
        ?? throw new InvalidDataException("A direct project reference must declare its target.");
}
