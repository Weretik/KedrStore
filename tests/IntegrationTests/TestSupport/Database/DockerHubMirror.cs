using System.Runtime.CompilerServices;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Images;

namespace IntegrationTests.TestSupport.Database;

/// <summary>
/// Pulls Docker Hub images (postgres) through Google's public mirror <c>mirror.gcr.io</c>: anonymous
/// Docker Hub pulls on shared CI runners hit «429 Too Many Requests» and failed the whole run.
/// </summary>
internal static class DockerHubMirror
{
    private const string Mirror = "mirror.gcr.io";

    [ModuleInitializer]
    internal static void Use() =>
        TestcontainersSettings.ImageNameSubstitution = image =>
            !string.IsNullOrEmpty(image.Registry) || image.Repository.StartsWith("testcontainers/", StringComparison.Ordinal)
                ? image
                : new DockerImage(
                    image.Repository.Contains('/') ? image.Repository : $"library/{image.Repository}",
                    Mirror,
                    image.Tag,
                    image.Digest,
                    image.Platform);
}
