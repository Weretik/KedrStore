using Catalog.Contracts.Sales;
using Sales.Application.Abstractions.Catalog;

namespace Sales.Infrastructure.Adapters.Catalog;

internal sealed class SitePriceCurrency(ICatalogSalesReader catalog) : ISitePriceCurrency
{
    public Task<string?> GetAsync(CancellationToken cancellationToken)
        => catalog.GetRetailPriceCurrencyAsync(cancellationToken);
}
