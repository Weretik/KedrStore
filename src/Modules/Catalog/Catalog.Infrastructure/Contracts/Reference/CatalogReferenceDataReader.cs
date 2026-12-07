using Catalog.Application.Abstractions.Persistence;
using Catalog.Contracts.Reference;
using Catalog.Domain.Categories;
using Catalog.Domain.PriceTypes;

namespace Catalog.Infrastructure.Contracts.Reference;

internal sealed class CatalogReferenceDataReader(IReadCatalogDbContext catalogDbContext) : ICatalogReferenceDataReader
{
    public async Task<HashSet<int>> GetExistingCategoryIdsAsync(
        IReadOnlyCollection<int> categoryIds,
        CancellationToken cancellationToken)
    {
        if (categoryIds.Count == 0)
            return [];

        var requestedIds = categoryIds
            .Distinct()
            .Select(ProductCategoryId.Create)
            .ToArray();

        return await catalogDbContext.Categories
            .AsNoTracking()
            .Where(item => requestedIds.Contains(item.Id))
            .Select(item => item.Id.Value)
            .ToHashSetAsync(cancellationToken);
    }

    public async Task<HashSet<int>> GetExistingPriceTypeIdsAsync(
        IReadOnlyCollection<int> priceTypeIds,
        CancellationToken cancellationToken)
    {
        if (priceTypeIds.Count == 0)
            return [];

        var requestedIds = priceTypeIds
            .Distinct()
            .Select(PriceTypeId.Create)
            .ToArray();

        return await catalogDbContext.PriceTypes
            .AsNoTracking()
            .Where(item => requestedIds.Contains(item.Id))
            .Select(item => item.Id.Value)
            .ToHashSetAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetCategoryNamesAsync(
        IReadOnlyCollection<int> categoryIds,
        CancellationToken cancellationToken)
    {
        if (categoryIds.Count == 0)
            return new Dictionary<int, string>();

        var requestedIds = categoryIds.Distinct().Select(ProductCategoryId.Create).ToArray();
        return await catalogDbContext.Categories
            .AsNoTracking()
            .Where(item => requestedIds.Contains(item.Id))
            .Select(item => new { Id = item.Id.Value, item.Name })
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, CatalogPriceTypeReference>> GetPriceTypesAsync(
        IReadOnlyCollection<int> priceTypeIds,
        CancellationToken cancellationToken)
    {
        if (priceTypeIds.Count == 0)
            return new Dictionary<int, CatalogPriceTypeReference>();

        var requestedIds = priceTypeIds.Distinct().Select(PriceTypeId.Create).ToArray();
        var rows = await catalogDbContext.PriceTypes
            .AsNoTracking()
            .Where(item => requestedIds.Contains(item.Id))
            .Select(item => new { item.Id, item.PriceTypeName, item.Currency })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(item => item.Id.Value,
            item => new CatalogPriceTypeReference(item.Id.Value, item.PriceTypeName, item.Currency.Value));
    }
}
