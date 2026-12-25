using BuildingBlocks.Domain.Identifiers;

namespace Catalog.Domain.Groups.Documents;

/// <summary>
/// A file a visitor downloads on the model page (an instruction, a certificate). A child of
/// <see cref="ProductGroupDocumentList"/>, changed only through <see cref="ProductGroupDocumentList.Replace"/>.
/// The ID stays when the file is replaced, so the download address stays too.
/// </summary>
public class ProductGroupDocument
{
    public ProductGroupDocumentId Id { get; private set; }
    public ProductGroupId GroupId { get; private set; }
    public MediaFileId FileId { get; private set; }
    public string TitleUk { get; private set; } = null!;
    public string TitleRu { get; private set; } = string.Empty;
    public short Position { get; private set; }

    private ProductGroupDocument() { }

    internal static ProductGroupDocument Create(ProductGroupId groupId, ProductGroupDocumentEntry entry, int position)
    {
        var document = new ProductGroupDocument { GroupId = groupId };
        document.Update(entry, position);
        return document;
    }

    /// <summary>Returns whether anything changed.</summary>
    internal bool Update(ProductGroupDocumentEntry entry, int position)
    {
        if ((FileId, TitleUk, TitleRu, (int)Position) == (entry.FileId, entry.Title.Uk, entry.Title.Ru, position))
            return false;

        (FileId, TitleUk, TitleRu, Position) = (entry.FileId, entry.Title.Uk, entry.Title.Ru, (short)position);
        return true;
    }
}
