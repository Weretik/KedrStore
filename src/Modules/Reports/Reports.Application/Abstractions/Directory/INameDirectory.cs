namespace Reports.Application.Abstractions.Directory;

/// <summary>
/// The Admin records a report name may stand for: products (by 1C code and name) or clients (by 1C code and name).
/// One implementation per <see cref="Kind"/>; the other modules answer through their contracts.
/// </summary>
public interface INameDirectory
{
    NameLinkKind Kind { get; }

    /// <summary>Every record, for matching names by key (R-7).</summary>
    Task<IReadOnlyList<DirectoryEntry>> ListAllAsync(CancellationToken cancellationToken);

    /// <summary>Records whose code or name contains every word of <paramref name="search"/>, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<DirectoryEntry>> SearchAsync(string search, int limit, CancellationToken cancellationToken);

    /// <summary>The record with this 1C code, or null.</summary>
    Task<DirectoryEntry?> FindAsync(string code, CancellationToken cancellationToken);
}

/// <summary>An Admin product or client: its 1C code and its name.</summary>
public sealed record DirectoryEntry(string Code, string Name);
