namespace Catalog.Application.Features.Products.Queries.ExportAdminProducts;

/// <summary>The products of the categories with their subcategories, or every product when no category is given.</summary>
public sealed record ExportAdminProductsQuery(IReadOnlyList<int> CategoryIds) : IQuery<Result<byte[]>>;
