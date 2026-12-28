using BuildingBlocks.Domain.Identifiers;
using Catalog.Domain.Warehouses;
using UnitTests.BuildingBlocks.Results;

namespace UnitTests.Catalog.Domain;

/// <summary>Spec catalog/017 WS-01…WS-04.</summary>
public sealed class WarehouseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void UpdateFromOneC_ChangesTheName_AndKeepsTheDescription()
    {
        var warehouse = Create("Склад 1");
        warehouse.Describe("  Вхід з двору  ");
        warehouse.Deactivate();

        Assert.True(warehouse.UpdateFromOneC(" Склад 1 новий ", Now.AddDays(1)).IsSuccess);

        Assert.Equal(("Склад 1 новий", "Вхід з двору", true, Now.AddDays(1)),
            (warehouse.Name, warehouse.Description, warehouse.IsActive, warehouse.SyncedAt));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Describe_WithoutText_ClearsIt(string? text)
    {
        var warehouse = Create("Склад 1");
        warehouse.Describe("Опис");

        warehouse.Describe(text);

        Assert.Null(warehouse.Description);
    }

    [Fact]
    public void Describe_RejectsATooLongText()
    {
        var error = DomainAssert.Fails(Create("Склад 1").Describe(new string('а', Warehouse.MaxDescriptionLength + 1)));

        Assert.Equal("Catalog.Warehouse.Description.TooLong", error.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void AWarehouse_NeedsACodeAndAName(string? value)
    {
        Assert.True(WarehouseId.Create(value).IsFailure);
        Assert.True(Warehouse.Create(WarehouseId.Create("1").Value, value, Now).IsFailure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Stock_IsOnlyPositive(int quantity) =>
        Assert.True(WarehouseStock.Create(ProductId.Create(1), WarehouseId.Create("1").Value, quantity).IsFailure);

    private static Warehouse Create(string name) =>
        Warehouse.Create(WarehouseId.Create("000000001").Value, name, Now).Value;
}
