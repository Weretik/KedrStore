using BuildingBlocks.Domain.Abstractions.Errors;

namespace Catalog.Domain.Warehouses;

public static class WarehouseErrors
{
    public static DomainError IdInvalid() =>
        new("Catalog.Warehouse.Id.Invalid", $"Потрібен код складу до {WarehouseId.MaxLength} символів.", Field: "WarehouseId");

    public static DomainError NameInvalid() =>
        new("Catalog.Warehouse.Name.Invalid", $"Потрібна назва складу до {Warehouse.MaxNameLength} символів.", Field: "Name");

    public static DomainError DescriptionTooLong() =>
        new("Catalog.Warehouse.Description.TooLong", $"Опис складу — до {Warehouse.MaxDescriptionLength} символів.",
            Field: "Description");

    public static DomainError QuantityNotPositive() =>
        new("Catalog.WarehouseStock.Quantity.NotPositive", "Залишок на складі має бути більшим за нуль.", Field: "Quantity");
}
