using BuildingBlocks.Domain.Identifiers;

namespace Catalog.Domain.Groups.Documents;

/// <summary>A line of the wanted document list; <c>Id</c> is <c>null</c> for a document added now.</summary>
public readonly record struct ProductGroupDocumentEntry(
    ProductGroupDocumentId? Id, MediaFileId FileId, ProductGroupDocumentTitle Title);
