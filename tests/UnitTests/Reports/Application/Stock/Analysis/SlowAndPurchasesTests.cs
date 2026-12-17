using Reports.Application.Features.StockAnalysis.Queries.GetSlowStock;
using Reports.Application.Features.StockAnalysis.Queries.GetStockPurchases;
using static UnitTests.Reports.Application.Stock.Analysis.StockSet;

namespace UnitTests.Reports.Application.Stock.Analysis;

/// <summary>Spec reports/003 S-12 «Залежі», S-13 «Перекупили», S-14 «Не докупили» and S-11 apart.</summary>
public sealed class SlowAndPurchasesTests
{
    [Fact]
    public void Slow_CountsNoSalesAndOverYear_AndExplainsEachRow()
    {
        var set = new StockSet().Stored(M(2026, 1), M(2026, 12))
            .Keep("a", M(2026, 1), M(2026, 12), 10).Sell("a", M(2026, 5), 1, 10)
            .Keep("b", M(2026, 1), M(2026, 12), 5)
            .Keep("c", M(2026, 1), M(2026, 12), 20)
            .Keep("d", M(2026, 1), M(2026, 12), 2);
        for (var month = 1; month <= 12; month++)
            set.Sell("c", M(2026, month), 1, 3).Sell("d", M(2026, month), 1, 3);
        set.Move("a", M(2026, 3), 0, 10, 0, 10);

        var result = SlowStockCalculator.Build(set.Scope(), new GetSlowStockQuery(MinMonths: 6));

        Assert.Equal((2, 15m, 100m), (result.Cards.NoSales3.Count, result.Cards.NoSales3.Pieces, result.Cards.NoSales3.Dollars));
        Assert.Equal(2, result.Cards.NoSales6.Count);
        Assert.Equal(1, result.Cards.NoSales12.Count);
        Assert.Equal((1, 20m, 60m), (result.Cards.OverYear.Count, result.Cards.OverYear.Pieces, result.Cards.OverYear.Dollars));
        Assert.Equal(2, result.Total);
        var a = result.Rows[0];
        Assert.Equal(("a", 7, "offer", M(2026, 5)), (a.Code, a.MonthsWithoutSales, a.Action, a.LastSaleMonth));
        Assert.Equal((M(2026, 3), 10m), (a.LastIncomingMonth, a.LastIncomingQuantity));
        Assert.Equal(24, a.Sold.Count);
        var b = result.Rows[1];
        Assert.Equal(("b", "sellOff", 0m), (b.Code, b.Action, b.Dollars));
        Assert.Null(b.MonthsOfCover);
        Assert.Equal(12, result.Trend.Count);
    }

    [Fact]
    public void OverYear_ListsStockAboveTwelveMonthsOfSales_WithDoNotBuy()
    {
        var set = new StockSet().Stored(M(2026, 1), M(2026, 12)).Keep("c", M(2026, 1), M(2026, 12), 20);
        for (var month = 1; month <= 12; month++)
            set.Sell("c", M(2026, month), 1, 3);

        var row = Assert.Single(SlowStockCalculator.Build(set.Scope(), new GetSlowStockQuery(Mode: SlowMode.OverYear)).Rows);

        Assert.Equal(("c", "doNotBuy", 20m), (row.Code, row.Action, row.MonthsOfCover));
    }

    [Fact]
    public void Purchases_FindOverboughtUnderboughtAndToOrder()
    {
        var set = new StockSet().Stored(M(2026, 1), M(2026, 12))
            .Move("o", M(2026, 7), 4, 20, 2, 22);
        for (var month = 1; month <= 6; month++)
            set.Sell("o", M(2026, month), 2, 10);
        for (var month = 1; month <= 12; month++)
            set.Sell("u", M(2026, month), month == 11 ? 2 : 6, month == 11 ? 2 : 6)
                .Move("u", M(2026, month), 6, 6, 6, month >= 11 ? 0 : 6);
        for (var month = 1; month <= 8; month++)
            set.Move("t", M(2026, month), 0, 10, 10, 0);
        var scope = set.Scope();

        var over = PurchasesCalculator.Build(scope, new GetStockPurchasesQuery());
        var under = PurchasesCalculator.Build(scope, new GetStockPurchasesQuery(Kind: PurchaseKind.Under));
        var toOrder = PurchasesCalculator.Build(scope, new GetStockPurchasesQuery(Kind: PurchaseKind.ToOrder));

        var o = Assert.Single(over.Over!);
        Assert.Equal((M(2026, 7), 2m, 11m, 16m, 80m, 6m),
            (o.IncomingMonth, o.AverageBefore, o.MonthsOfCover, o.Extra, o.ExtraDollars, o.NextBatchMax));
        Assert.Null(over.Under);
        var u = Assert.Single(under.Under!);
        Assert.Equal([M(2026, 11)], u.ZeroMonths);
        Assert.Equal((4m, 4m, 6m, 6m), (u.Lost, u.LostDollars, u.KeepMinimum, u.Median));
        Assert.Equal("t", Assert.Single(toOrder.ToOrder!).Code);
        Assert.Equal((1, 1, 1), (over.Cards.Over.Count, over.Cards.Under.Count, over.Cards.ToOrder.Count));
    }
}
