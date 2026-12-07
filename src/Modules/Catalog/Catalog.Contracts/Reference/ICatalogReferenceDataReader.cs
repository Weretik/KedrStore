namespace Catalog.Contracts.Reference;

public interface ICatalogReferenceDataReader
{
    Task<HashSet<int>> GetExistingCategoryIdsAsync(
        IReadOnlyCollection<int> categoryIds,
        CancellationToken cancellationToken);

    Task<HashSet<int>> GetExistingPriceTypeIdsAsync(
        IReadOnlyCollection<int> priceTypeIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<int, string>> GetCategoryNamesAsync(
        IReadOnlyCollection<int> categoryIds,
        CancellationToken cancellationToken);

    /// <summary>The names and currencies of the price types that exist among <paramref name="priceTypeIds"/>.</summary>
    Task<IReadOnlyDictionary<int, CatalogPriceTypeReference>> GetPriceTypesAsync(
        IReadOnlyCollection<int> priceTypeIds,
        CancellationToken cancellationToken);
}

/// <param name="Currency">«UAH» or «USD» (spec sales/010 R-01).</param>
public sealed record CatalogPriceTypeReference(int Id, string Name, string Currency);
