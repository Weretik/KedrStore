using Reports.Application.Abstractions.Directory;

namespace Reports.Application.Features.NameLinks.Shared;

/// <summary>Picks the directory of products or of clients for a kind of name.</summary>
public sealed class NameDirectories(IEnumerable<INameDirectory> directories)
{
    public INameDirectory For(NameLinkKind kind) =>
        directories.FirstOrDefault(directory => directory.Kind == kind)
        ?? throw new InvalidOperationException($"No name directory is registered for {kind}.");
}
