using ArchitectureTests.TestSupport;

namespace ArchitectureTests.Modules.AiAdapters;

/// <summary>
/// An MCP server is an inbound adapter (an AI client calls us), so a module's tools live in its optional sixth project,
/// <c>&lt;Module&gt;.Mcp</c>, never in the host, Infrastructure or another module (ADR-0019). The rules hold while no
/// module has tools yet, so the first <c>Mcp</c> project already lands inside them.
/// </summary>
public sealed class McpAdapterTests
{
    private const string McpSdkPrefix = "ModelContextProtocol";
    private static readonly RepositoryProjectGraph Graph = RepositoryProjectGraph.Load();

    [Fact]
    public void McpProjects_ReferenceOnlyTheirOwnApplicationAndContracts_OtherContracts_AndBuildingBlocksApi()
    {
        var violations = SourceProjects()
            .Where(project => IsMcpProject(project.Name))
            .SelectMany(project => project.References
                .Where(reference => !IsAllowedMcpReference(ModuleOf(project.Name), reference))
                .Select(reference => $"{project.Name} -> {reference}"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void McpProject_IsReferencedOnlyByItsOwnModuleApi_ForRegistration()
    {
        var violations = SourceProjects()
            .SelectMany(project => project.References
                .Where(IsMcpProject)
                .Where(reference => project.Name != $"{ModuleOf(reference)}.Api")
                .Select(reference => $"{project.Name} -> {reference}"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void McpSdk_IsReferencedOnlyByMcpProjects_AndBuildingBlocksApi()
    {
        var violations = SourceProjects()
            .Where(project => project.Packages.Any(package => package.StartsWith(McpSdkPrefix, StringComparison.Ordinal)))
            .Where(project => !IsMcpProject(project.Name) && project.Name != "BuildingBlocks.Api")
            .Select(project => project.Name)
            .ToArray();

        Assert.Empty(violations);
    }

    private static bool IsAllowedMcpReference(string module, string reference)
        => reference == $"{module}.Application" ||
           reference.EndsWith(".Contracts", StringComparison.Ordinal) ||
           reference == "BuildingBlocks.Api";

    private static bool IsMcpProject(string name) => name.EndsWith(".Mcp", StringComparison.Ordinal);

    private static string ModuleOf(string projectName) => projectName[..projectName.LastIndexOf('.')];

    private static IEnumerable<ProjectNode> SourceProjects()
        => Graph.Projects.Where(project => IsUnder(project.Path, "src"));

    private static bool IsUnder(string path, string top)
        => Path.GetRelativePath(RepositoryRoot.Find(), path)
            .StartsWith(top + Path.DirectorySeparatorChar, StringComparison.Ordinal);
}
