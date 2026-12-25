namespace Catalog.Contracts.SiteModels;

/// <summary>A document of a model (spec catalog/016); <c>TitleRu</c> is empty when only the Ukrainian title is written.</summary>
public sealed record SiteModelDocumentDto(
    int Id, long FileId, string TitleUk, string TitleRu, string FileName, long SizeBytes, string Url);

/// <summary>The model's documents in site order; <c>Version</c> (0 until first saved) goes back with the next save.</summary>
public sealed record SiteModelDocumentsDto(uint Version, IReadOnlyList<SiteModelDocumentDto> Items);

/// <summary>An uploaded PDF; it reaches the site only when a save of the model's documents names its <c>FileId</c>.</summary>
public sealed record SiteModelDocumentFileDto(long FileId, string FileName, long SizeBytes, string Url);

/// <summary>
/// The whole wanted list, in site order: a document left out is removed with its file. <c>Version</c> is the one the
/// form read: when the list changed since, the save answers 409; without it the save is not checked.
/// </summary>
public sealed record SetSiteModelDocumentsRequest
{
    public uint? Version { get; init; }
    public IReadOnlyList<SetSiteModelDocumentItem> Items { get; init; } = [];
}

/// <summary><c>Id</c> is null for a new document; <c>FileId</c> is the kept file or a newly uploaded one.</summary>
public sealed record SetSiteModelDocumentItem
{
    public int? Id { get; init; }
    public long FileId { get; init; }
    public string TitleUk { get; init; } = string.Empty;
    public string? TitleRu { get; init; }
}
