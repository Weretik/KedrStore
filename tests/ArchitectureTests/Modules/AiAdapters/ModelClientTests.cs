using ArchitectureTests.TestSupport;

namespace ArchitectureTests.Modules.AiAdapters;

/// <summary>
/// Calling a model is an outbound adapter (we call an AI provider), so the client and its packages live in
/// Infrastructure (or a shared <c>BuildingBlocks.Integrations.&lt;Provider&gt;</c> project) behind a port that Application
/// declares, like any other external system (ADR-0019).
/// </summary>
public sealed class ModelClientTests
{
    private static readonly string[] ModelPackagePrefixes =
    [
        "Microsoft.Extensions.AI",
        "Microsoft.Agents.AI",
        "Microsoft.SemanticKernel",
        "OpenAI",
        "Azure.AI.OpenAI",
        "Anthropic",
        "Google.GenAI",
    ];

    private static readonly RepositoryProjectGraph Graph = RepositoryProjectGraph.Load();

    [Fact]
    public void ModelClientPackages_AreReferencedOnlyByInfrastructureAndIntegrationProjects()
    {
        var violations = Graph.Projects
            .Where(project => Path.GetRelativePath(RepositoryRoot.Find(), project.Path)
                .StartsWith("src" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(project => !project.Name.EndsWith(".Infrastructure", StringComparison.Ordinal) &&
                              !project.Name.StartsWith("BuildingBlocks.Integrations.", StringComparison.Ordinal))
            .SelectMany(project => project.Packages
                .Where(package => ModelPackagePrefixes.Any(prefix => package.StartsWith(prefix, StringComparison.Ordinal)))
                .Select(package => $"{project.Name} -> {package}"))
            .ToArray();

        Assert.Empty(violations);
    }
}
