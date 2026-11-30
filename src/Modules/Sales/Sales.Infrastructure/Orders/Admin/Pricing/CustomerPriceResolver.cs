using BuildingBlocks.Domain.Monetary;
using Catalog.Contracts.Sales;
using Sales.Application.Abstractions.Orders;
using Sales.Application.Features.OrderWorkspace.Shared;
using Sales.Application.Abstractions.Workspace.Pricing;

namespace Sales.Infrastructure.Orders;

/// <summary>
/// Picks a customer's price for products: the price type of the nearest category rule on the product's category or any
/// of its ancestors, otherwise the customer's default price type. The price is in that type's currency, UAH or USD,
/// and is never converted (spec sales/010 R-02, R-08).
/// </summary>
internal sealed class CustomerPriceResolver(SalesDbContext salesDb, ICatalogSalesReader catalog)
{
    /// <param name="Currency">The price's currency, or the price type's when the product has no price; null for an unknown type.</param>
    internal sealed record PricedProduct(int ProductId, string Name, decimal Stock, Money? UnitPrice, CurrencyCode? Currency);

    internal async Task<DomainResult<IReadOnlyDictionary<int, PricedProduct>>> ResolveAsync(
        string counterpartyId, IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        var id = CounterpartyId.FromStorage(counterpartyId);
        var customer = await salesDb.Counterparties.AsNoTracking()
            .Where(x => x.Id == id && !x.IsDeleted)
            .Select(x => new { x.Id, DefaultPriceTypeId = x.DefaultPriceTypeId.Value })
            .SingleOrDefaultAsync(ct);
        if (customer is null)
            return WorkspaceErrors.CustomerNotFound();

        var rules = (await salesDb.CounterpartyCategoryPriceTypes.AsNoTracking()
                .Where(x => x.CounterpartyId == id)
                .Select(x => new { CategoryId = x.CategoryId.Value, PriceTypeId = x.PriceTypeId.Value })
                .ToListAsync(ct))
            .GroupBy(x => x.CategoryId)
            .ToDictionary(x => x.Key, x => x.First().PriceTypeId);
        var products = await catalog.GetProductsAsync(ids, ct);
        var parents = rules.Count == 0
            ? new Dictionary<int, int?>()
            : await catalog.GetCategoryParentsAsync(ct);
        var prices = (await catalog.GetPricesAsync(ids, ct))
            .ToLookup(x => (x.ProductId, x.PriceTypeId));
        var typeCurrencies = await catalog.GetPriceTypeCurrenciesAsync(ct);

        return DomainResult<IReadOnlyDictionary<int, PricedProduct>>.Success(products.ToDictionary(x => x.Id, product =>
        {
            var typeId = RulePriceType(product.CategoryId, rules, parents) ?? customer.DefaultPriceTypeId;
            var price = prices[(product.Id, typeId)].FirstOrDefault();
            var money = price is null ? null : ToMoney(price.Amount, price.Currency);
            var currency = money?.Currency ?? (typeCurrencies.TryGetValue(typeId, out var code) ? Currency(code) : null);
            return new PricedProduct(product.Id, product.Name, product.Stock, money, currency);
        }));
    }

    /// <summary>The request passed the workspace validator.</summary>
    internal async Task<DomainResult<WorkspaceCustomerPrices>> GetCustomerPricesAsync(
        WorkspaceCustomerPricesRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var counterpartyId = request.CounterpartyId.Trim();
        var ids = request.ProductIds.Distinct(StringComparer.Ordinal)
            .Select(x => int.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var priced = await ResolveAsync(counterpartyId, ids, ct);
        if (priced.IsFailure)
            return priced.Error!;
        return new WorkspaceCustomerPrices(counterpartyId, ids
            .Select(id => priced.Value.TryGetValue(id, out var product)
                ? new WorkspaceCustomerPrice(Text(id), product.UnitPrice?.Amount, product.Currency?.Value)
                : new WorkspaceCustomerPrice(Text(id), null, null))
            .ToArray());
    }

    private static string Text(int id) => id.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static CurrencyCode? Currency(string code)
        => CurrencyCode.Create(code) is { IsSuccess: true } created ? created.Value : null;

    private static Money? ToMoney(decimal amount, string code)
        => Currency(code) is { } currency ? Money.Create(amount, currency).Value : null;

    private static int? RulePriceType(int categoryId, IReadOnlyDictionary<int, int> rules,
        IReadOnlyDictionary<int, int?> parents)
    {
        int? current = categoryId;
        // The depth guard stops a malformed parent cycle from looping forever.
        for (var depth = 0; current is { } id && depth < 32; depth++)
        {
            if (rules.TryGetValue(id, out var typeId))
                return typeId;
            current = parents.TryGetValue(id, out var parent) ? parent : null;
        }
        return null;
    }
}
