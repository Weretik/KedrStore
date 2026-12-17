namespace Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;

/// <param name="TargetMonth">The month to buy for.</param>
/// <param name="BaseMonth">The newest whole movement month before it: the averages are up to its end.</param>
/// <param name="StockDate">The last day of the newest stored movement month: «stock now».</param>
public sealed record StockForecastDto(
    DateOnly TargetMonth,
    DateOnly BaseMonth,
    DateOnly StockDate,
    int Cover,
    ForecastCardsDto Cards,
    StockSeasonalityDto Seasonality,
    int Page,
    int PageSize,
    int Total,
    IReadOnlyList<ForecastRowDto> Rows);

/// <param name="TargetChange">The target month's seasonality index against the average month, percent.</param>
/// <param name="ToOrderLeftOut">«Під замовлення» codes (S-11) not forecast.</param>
/// <param name="SlowLeftOut">Codes without a sale for 3+ months with stock (S-12) not forecast.</param>
public sealed record ForecastCardsDto(int Count, decimal Pieces, decimal Dollars, decimal TargetChange,
    int ToOrderLeftOut, int SlowLeftOut);

/// <param name="Index">Calendar months 1–12: the month's dollars ÷ the average month (1.00 = average).</param>
/// <param name="Years">Dollars of each whole stored sales month, by year (null: not stored or not whole).</param>
public sealed record StockSeasonalityDto(IReadOnlyList<decimal> Index, IReadOnlyList<SeasonYearDto> Years);

public sealed record SeasonYearDto(int Year, IReadOnlyList<decimal?> Dollars);

/// <param name="Forecast">Expected sales of the target month and the two after it.</param>
/// <param name="DaysOfStock">Stock now ÷ the daily sale.</param>
public sealed record ForecastRowDto(
    string Code,
    string Name,
    string? Group,
    decimal StockNow,
    decimal AveragePerMonth,
    decimal? SoldSameMonthLastYear,
    IReadOnlyList<decimal> Forecast,
    decimal? DaysOfStock,
    decimal Buy,
    decimal BuyDollars,
    decimal MedianPerMonth);
