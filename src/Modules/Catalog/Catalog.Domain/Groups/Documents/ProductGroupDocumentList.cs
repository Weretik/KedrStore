namespace Catalog.Domain.Groups.Documents;

/// <summary>
/// The documents of one model in the order the site shows them (spec catalog/016). A root of its own next to the
/// model, as its texts are, so saving documents never competes with the 1C sync that changes models.
/// </summary>
public class ProductGroupDocumentList : IAggregateRoot
{
    public const int MaxDocuments = 10;

    private readonly List<ProductGroupDocument> _documents = [];

    public ProductGroupId GroupId { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    /// <summary>Row version (PostgreSQL <c>xmin</c>): the admin form sends it back, so a save over newer data answers 409.</summary>
    public uint Version { get; private set; }
    public IReadOnlyList<ProductGroupDocument> Documents => _documents;

    private ProductGroupDocumentList() { }

    public static ProductGroupDocumentList Create(ProductGroupId groupId, DateTimeOffset now)
        => new() { GroupId = groupId, UpdatedAt = now };

    /// <summary>
    /// Makes the list exactly <paramref name="entries"/>, in that order: known documents are updated, missing ones are
    /// removed, new ones are added. Returns whether anything changed.
    /// </summary>
    public DomainResult<bool> Replace(IReadOnlyList<ProductGroupDocumentEntry> entries, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count > MaxDocuments)
            return ProductGroupErrors.TooManyDocuments(MaxDocuments);
        if (entries.Select(entry => entry.FileId).Distinct().Count() != entries.Count)
            return ProductGroupErrors.DocumentFileRepeated();
        var keptIds = entries.Select(entry => entry.Id).OfType<ProductGroupDocumentId>().ToList();
        if (keptIds.Distinct().Count() != keptIds.Count || keptIds.Except(_documents.Select(item => item.Id)).Any())
            return ProductGroupErrors.DocumentNotFound();

        // A file stays with its document: moving it to another one would break its unique owner during the save.
        if (entries.Any(entry => _documents.Exists(item => item.FileId == entry.FileId && item.Id != entry.Id)))
            return ProductGroupErrors.DocumentFileRepeated();

        var changed = _documents.RemoveAll(document => !keptIds.Contains(document.Id)) > 0;
        for (var position = 0; position < entries.Count; position++)
        {
            var entry = entries[position];
            if (entry.Id is { } id)
            {
                changed |= _documents.Single(document => document.Id == id).Update(entry, position);
            }
            else
            {
                _documents.Add(ProductGroupDocument.Create(GroupId, entry, position));
                changed = true;
            }
        }

        if (changed)
            UpdatedAt = now;
        return changed;
    }
}
