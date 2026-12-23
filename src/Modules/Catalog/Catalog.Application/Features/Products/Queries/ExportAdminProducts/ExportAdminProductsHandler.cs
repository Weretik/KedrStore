using Catalog.Application.Abstractions.Files;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.Categories.Shared.Tree;

namespace Catalog.Application.Features.Products.Queries.ExportAdminProducts;

public sealed class ExportAdminProductsHandler(IReadCatalogDbContext catalogDbContext, IProductExportWriter writer)
    : IQueryHandler<ExportAdminProductsQuery, Result<byte[]>>
{
    public async ValueTask<Result<byte[]>> Handle(ExportAdminProductsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var products = catalogDbContext.ProductListProjections.AsNoTracking();
        if (query.CategoryIds.Count > 0)
        {
            var categoryIds = await CategoryTreeIds.ForSelectedTreesAsync(
                catalogDbContext.Categories.AsNoTracking(), query.CategoryIds, cancellationToken);
            if (categoryIds is null)
            {
                return Result<byte[]>.Invalid(new ValidationError("categoryIds",
                    "Категорії вже немає. Оновіть сторінку й виберіть категорії ще раз.", null, ValidationSeverity.Error));
            }

            products = products.Where(projection => categoryIds.Contains(projection.CategoryId));
        }

        var rows = await products
            .OrderBy(projection => projection.ProductId)
            .Select(projection => new ProductExportRow(projection.ProductId.Value, projection.NameUk,
                projection.ExportToSite, projection.IsNew, projection.IsSale))
            .ToListAsync(cancellationToken);

        return Result.Success(writer.Write(rows));
    }
}
