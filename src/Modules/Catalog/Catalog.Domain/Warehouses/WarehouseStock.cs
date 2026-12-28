namespace Catalog.Domain.Warehouses;

/// <summary>
/// How much of a product one warehouse holds, as 1C last sent it (spec catalog/017 WS-04). A row exists only for a
/// positive quantity, so «where it is» is a plain read. The product's total stock stays on <c>Product.Stock</c>.
/// </summary>
public sealed class WarehouseStock : IAggregateRoot
{
    /// <summary>Decimals the quantity is stored with.</summary>
    public const int QuantityDecimals = 2;

    public ProductId ProductId { get; private set; }
    public WarehouseId WarehouseId { get; private set; }
    public decimal Quantity { get; private set; }

    private WarehouseStock() { }

    public static DomainResult<WarehouseStock> Create(ProductId productId, WarehouseId warehouseId, decimal quantity)
    {
        var stock = new WarehouseStock { ProductId = productId, WarehouseId = warehouseId };
        var changed = stock.ChangeQuantity(quantity);
        return changed.IsFailure ? changed.Error! : stock;
    }

    public DomainResult ChangeQuantity(decimal quantity)
    {
        if (quantity <= 0m)
            return WarehouseErrors.QuantityNotPositive();

        Quantity = quantity;
        return DomainResult.Success();
    }
}
