using BuildingBlocks.Domain.Identifiers;
using BuildingBlocks.Domain.Monetary;
using Sales.Domain.Orders;
using Sales.Domain.Orders.ValueObjects;
using UnitTests.BuildingBlocks.Results;

namespace UnitTests.Sales.Domain;

/// <summary>Spec sales/010 R-04, R-05: one order per currency of a checkout, marked for 1C.</summary>
public sealed class OrderCheckoutTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Checkout = Guid.CreateVersion7(Now);

    [Fact]
    public void ACheckoutOrder_CarriesItsCurrencyCheckoutAndLabel()
    {
        var order = DomainAssert.Succeeds(CheckoutOrder("Терміново", CurrencyCode.Usd));

        Assert.Equal((CurrencyCode.Usd, (Guid?)Checkout), (order.Currency, order.CheckoutId));
        Assert.Equal("Терміново · Доларова заявка", order.Comment);
    }

    [Fact]
    public void ACheckoutOrder_WithoutAComment_GetsOnlyTheLabel()
        => Assert.Equal("Гривнева заявка", DomainAssert.Succeeds(CheckoutOrder(null, CurrencyCode.Uah)).Comment);

    [Fact]
    public void LinkCheckoutPair_AppendsThePairNumber()
    {
        var order = DomainAssert.Succeeds(CheckoutOrder("  ", CurrencyCode.Uah));

        DomainAssert.Succeeds(order.LinkCheckoutPair("SO-20261130-42"));

        Assert.Equal("Гривнева заявка · пара: SO-20261130-42", order.Comment);
    }

    [Fact]
    public void TheLongestManagerComment_StillFitsWithTheLabelAndPair()
    {
        var comment = new string('к', OrderCheckoutComment.ManagerCommentMaxLength);
        var order = DomainAssert.Succeeds(CheckoutOrder(comment, CurrencyCode.Usd));

        DomainAssert.Succeeds(order.LinkCheckoutPair(new string('9', Order.OrderNumberMaxLength)));

        Assert.True(order.Comment!.Length <= Order.CommentMaxLength);
    }

    [Fact]
    public void AnOrdinaryOrder_IsInHryvniasWithoutACheckout()
    {
        var order = DomainAssert.Succeeds(Order.Create("SO-1", "customer-1", null, [Line()], Now));

        Assert.Equal((CurrencyCode.Uah, (Guid?)null), (order.Currency, order.CheckoutId));
        Assert.Equal("sales.order.not_from_checkout", DomainAssert.Fails(order.LinkCheckoutPair("SO-2")).Code);
    }

    [Fact]
    public void ACheckoutOrder_KeepsTheChosenDeliveryDate()
    {
        var today = new DateOnly(2026, 11, 30);
        var date = DomainAssert.Succeeds(DeliveryDate.Create(today, today));

        var order = DomainAssert.Succeeds(
            Order.CreateFromCheckout("SO-1", "customer-1", null, CurrencyCode.Uah, Checkout, [Line()], Now, date));

        Assert.Equal(today, order.DeliveryDate?.Value);
        Assert.Null(DomainAssert.Succeeds(CheckoutOrder(null, CurrencyCode.Uah)).DeliveryDate);
    }

    [Fact]
    public void ADeliveryDate_CannotBeInThePast()
        => Assert.Equal("sales.order.delivery_date_in_past",
            DomainAssert.Fails(DeliveryDate.Create(new DateOnly(2026, 11, 29), new DateOnly(2026, 11, 30))).Code);

    [Fact]
    public void ACheckoutOrder_NeedsACurrencyAndACheckout()
    {
        Assert.Equal("Money.Currency.Required",
            DomainAssert.Fails(Order.CreateFromCheckout("SO-1", "customer-1", null, default, Checkout, [Line()], Now)).Code);
        Assert.Equal("sales.order.checkout_id_required",
            DomainAssert.Fails(Order.CreateFromCheckout("SO-1", "customer-1", null, CurrencyCode.Uah, Guid.Empty, [Line()], Now)).Code);
    }

    private static global::BuildingBlocks.Domain.Results.DomainResult<Order> CheckoutOrder(string? comment, CurrencyCode currency)
        => Order.CreateFromCheckout("SO-1", "customer-1", comment, currency, Checkout, [Line()], Now);

    private static OrderLine Line() => OrderLine.Create(ProductId.Create(1), "Ручка", 1, 10m).Value;
}
