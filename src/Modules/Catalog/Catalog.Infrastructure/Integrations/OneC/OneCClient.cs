using BuildingBlocks.Integrations.OneC.Factory;
using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Features.OneCSync.Source;
using Catalog.Application.Features.OneCSync.Source.Prices;
using Catalog.Application.Features.OneCSync.Source.Warehouses;

namespace Catalog.Infrastructure.Integrations.OneC;

public class OneCClient(OneCSoapClientFactory factory) : IOneCClient
{
    public async Task<IReadOnlyList<OneCPriceTypeDto>> GetPriceTypesAsync(CancellationToken cancellationToken)
    {
        var client = factory.Create();
        var resp = await client.GetPriceTypesAsync();
        var list = resp?.@return;

        if (list is null || list.Length == 0)
            return [];

        return list.Select(x => new OneCPriceTypeDto(
            PriceTypeId: AsId(x.PriceTypeId),
            PriceTypeName: AsString(x.PriceTypeName))
        ).ToArray();
    }

    public async Task<IReadOnlyList<OneCCategoryDto>> GetCategoriesAsync(string rootCategoryId, CancellationToken cancellationToken)
    {
        var client = factory.Create();
        var resp = await client.GetCategoriesAsync(rootCategoryId);
        var list = resp?.@return;

        if (list is null || list.Length == 0)
            return [];

        return list.Select(x => new OneCCategoryDto(
                CategoryId: AsId(x.CategoryId),
                ParentId: AsIdOrNull(x.ParentId),
                CategoryName: AsString(x.CategoryName),
                CategoryPath: AsString(x.CategoryPath))
        ).ToArray();
    }

    public async Task<IReadOnlyList<OneCProductDto>> GetProductDetailsAsync(string rootCategoryId, CancellationToken cancellationToken)
    {
        var client = factory.Create();
        var resp = await client.GetProductDetailsAsync(rootCategoryId);
        var list = resp?.@return;

        if (list is null || list.Length == 0)
            return [];

        return list.Select(x => new OneCProductDto(
                Id: AsId(x.id),
                Name: AsString(x.name),
                CategoryPath: AsString(x.CategoryPath),
                Manufacturer: AsString(x.Manufacturer),
                IsSale: AsBool(x.IsSale),
                IsNew: AsBool(x.IsNew),
                ExportToSite: AsBool(x.ExportToSite),
                QuantityInPack: AsInt(x.QuantityInPack))
        ).ToArray();
    }

    public async Task<IReadOnlyList<OneCStockDto>> GetProductStocksAsync(string rootCategoryId, CancellationToken cancellationToken)
    {
        var client = factory.Create();
        var resp = await client.GetProductStocksAsync(rootCategoryId);
        var list = resp?.@return;

        if (list is null || list.Length == 0)
            return [];

        return list.Select(x => new OneCStockDto(
                Id: AsId(x.id),
                Stock: AsStockQuantity(x.Stock))
        ).ToArray();
    }

    public async Task<IReadOnlyList<OneCPriceDto>> GetProductPricesAsync(string rootCategoryId, CancellationToken cancellationToken)
    {
        var client = factory.Create();
        var resp = await client.GetProductPricesAsync(rootCategoryId);
        var list = resp?.@return;

        if (list is null || list.Length == 0)
            return [];

        return list.Select(x => new OneCPriceDto(
                ProductId: AsId(x.id),
                PriceTypeId: AsId(x.PriceTypeId),
                Price: AsDecimal(x.Price))
        ).ToArray();
    }

    public async Task<IReadOnlyList<OneCWarehouseDto>> GetWarehousesAsync(CancellationToken cancellationToken)
    {
        var client = factory.Create();
        var resp = await client.GetWarehousesAsync();

        return (resp?.@return ?? [])
            .Select(x => new OneCWarehouseDto(Id: AsString(x.WarehouseId), Name: AsString(x.WarehouseName)))
            .ToArray();
    }

    public async Task<IReadOnlyList<OneCWarehouseStockDto>> GetProductStocksByWarehouseAsync(string rootCategoryId, CancellationToken cancellationToken)
    {
        var client = factory.Create();
        var resp = await client.GetProductStocksByWarehouseAsync(rootCategoryId);

        return (resp?.@return ?? [])
            .Select(x => new OneCWarehouseStockDto(
                ProductId: AsId(x.id),
                WarehouseId: AsString(x.WarehouseId),
                Stock: AsStockQuantity(x.Stock)))
            .ToArray();
    }

    private static int AsId(object? value)
    {
        var s = value?.ToString()?.Trim();

        if (string.IsNullOrEmpty(s))
            return 0;

        return int.TryParse(s.TrimStart('0'), out var id) ? id : 0;
    }

    private static int? AsIdOrNull(object? value)
    {
        var s = value?.ToString()?.Trim();

        if (string.IsNullOrEmpty(s))
            return null;

        return int.TryParse(s.TrimStart('0'), out var id) ? id : 0;
    }

    private static string AsString(object? value) => value?.ToString()?.Trim() ?? string.Empty;

    private static bool AsBool(object? value)
    {
        if (value is bool boolean)
            return boolean;

        var normalized = value?.ToString()?.Trim();
        if (string.IsNullOrEmpty(normalized))
            return false;

        return normalized.Equals("true", StringComparison.OrdinalIgnoreCase)
               || normalized == "1"
               || normalized.Equals("yes", StringComparison.OrdinalIgnoreCase)
               || normalized.Equals("да", StringComparison.OrdinalIgnoreCase)
               || normalized.Equals("так", StringComparison.OrdinalIgnoreCase);
    }

    private static int AsInt(object? value)
        => int.TryParse(value?.ToString(), out var i) ? i : 0;

    private static decimal AsDecimal(object? value)
        => decimal.TryParse(value?.ToString(), out var num) ? num : 0m;

    private static decimal AsStockQuantity(object? value)
    {
        var text = value?.ToString()?.Trim();
        if (string.IsNullOrWhiteSpace(text))
            return 0m;

        if (!TryParseDecimal(text, out var parsed))
            return 0m;

        return Math.Ceiling(parsed);
    }

    private static bool TryParseDecimal(string text, out decimal value)
    {
        const NumberStyles styles = NumberStyles.Number | NumberStyles.AllowLeadingSign;

        if (decimal.TryParse(text, styles, CultureInfo.GetCultureInfo("uk-UA"), out value))
            return true;

        if (decimal.TryParse(text, styles, CultureInfo.GetCultureInfo("ru-RU"), out value))
            return true;

        if (decimal.TryParse(text, styles, CultureInfo.InvariantCulture, out value))
            return true;

        return false;
    }
}
