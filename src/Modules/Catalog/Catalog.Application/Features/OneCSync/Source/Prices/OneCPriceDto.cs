namespace Catalog.Application.Features.OneCSync.Source.Prices;

/// <summary>A 1C price: 1C sends no currency, the price takes its price type's (spec sales/010 R-02).</summary>
public record OneCPriceDto(int ProductId, int PriceTypeId, decimal Price);
