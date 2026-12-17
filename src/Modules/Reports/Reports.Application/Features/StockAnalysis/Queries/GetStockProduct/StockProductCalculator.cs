using Reports.Application.Features.StockAnalysis.Shared.Data;
using Reports.Application.Features.StockAnalysis.Shared.Rules;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockProduct;

/// <summary>S-21: one code's status, recommendation, months and buyers. Pure.</summary>
public static class StockProductCalculator
{
    public const int SeriesMonths = 24;
    public const int TopBuyers = 5;

    public static StockProductDto Build(StockScope scope, ProductSeries series, IReadOnlyList<StockProductBuyerDto> buyers)
    {
        var m = scope.Month;
        var data = scope.Data;
        var newest = data.NewestStockMonth!;
        var stock = scope.Stock(series);
        var average = scope.Average(series);
        var cover = StockRules.Cover(stock, average);
        var without = StockRules.MonthsWithoutSales(series, m);
        var lastSale = StockRules.LastSale(series, m);
        var incoming = StockRules.LastIncoming(series, m);
        var status = Status(scope, series);

        var months = scope.MonthsUpTo(SeriesMonths).Select(month =>
            {
                var index = data.Timeline.IndexOf(month);
                var cell = index >= 0 ? series.Movement[index] : null;
                return new StockProductMonthDto(month, index >= 0 ? series.Sold[index] : 0m, cell?.In, cell?.Out,
                    cell?.End);
            })
            .ToList();

        return new StockProductDto(series.Code, series.Name, series.Group, scope.MonthDate, stock,
            StockRules.Stock(series, data.Timeline.IndexOf(newest.Month)), newest.PeriodTo, StockRules.One(average),
            StockRules.One(cover), scope.RoundedPrice(series), StockRules.Money(scope.Money(series, stock)),
            lastSale is { } sale ? data.Timeline[sale] : null, without,
            incoming is { } batch ? data.Timeline[batch.Month] : null, incoming?.Quantity, status,
            Recommend(scope, status, average, cover, without),
            months,
            buyers.OrderByDescending(buyer => buyer.Quantity).ThenBy(buyer => buyer.Name, StringComparer.Ordinal)
                .Take(TopBuyers).ToList(), StockRules.One(scope.Median(series)));
    }

    /// <summary>The first that applies: «під замовлення», slow, over a year, overbought, underbought, normal.</summary>
    public static string Status(StockScope scope, ProductSeries series)
    {
        if (scope.IsToOrder(series))
            return "toOrder";
        switch (scope.Slow(series))
        {
            case SlowKind.NoSales:
                return "slow";
            case SlowKind.OverYear:
                return "overYear";
        }

        if (PurchaseRules.FindOverbought(series, scope.Window) is not null)
            return "overbought";
        return PurchaseRules.FindUnderbought(series, scope.Month, scope.Window) is not null ? "underbought" : "normal";
    }

    public static StockRecommendationDto Recommend(StockScope scope, string status, decimal average, decimal? cover,
        int without) =>
        status switch
        {
            "slow" => new(without >= SlowRules.SellOffMonths ? "sellOff" : "offer", null, null),
            "overYear" or "overbought" => new("doNotBuy",
                scope.MonthDate.AddMonths((int)Math.Floor(cover ?? 0m)),
                Math.Max(1m, Math.Round(PurchaseRules.BatchMonths * average, MidpointRounding.AwayFromZero))),
            "underbought" => new("keepMinimum", null, Math.Round(average, MidpointRounding.AwayFromZero)),
            _ => new("none", null, null),
        };
}
