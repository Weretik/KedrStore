namespace Reports.Application.Features.Overview.Queries.GetSalesOverview;

/// <summary>
/// R-14: one month at a glance, in dollars only (owner 2026-12-16). <c>UsualMonthTurnover</c> is the median whole
/// month of the compared months (R-23), <c>MeanMonthTurnover</c> their average. <c>Base</c> is «usual» or «lastYear»: what the
/// drivers are measured against; the figures carry both. A month still running is compared with the same part of a
/// month (<c>IsWholeMonth</c> false).
/// </summary>
public sealed record SalesOverviewDto(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsWholeMonth,
    IReadOnlyList<DateOnly> ComparedMonths,
    DateOnly? LastYearMonth,
    string Base,
    OverviewFigureDto Turnover,
    OverviewFigureDto Buyers,
    OverviewFigureDto Products,
    OverviewFigureDto AverageCheck,
    decimal UsualMonthTurnover,
    IReadOnlyList<OverviewMonthDto> Months,
    OverviewDriversDto ProductDrivers,
    OverviewDriversDto BuyerDrivers,
    IReadOnlyList<LostBuyerDto> LostBuyers,
    int LostBuyersTotal,
    IReadOnlyList<NewBuyerDto> NewBuyers,
    int NewBuyersTotal,
    decimal MeanMonthTurnover);

/// <param name="Usual">«Зазвичай» for this period: the median of the compared months (R-23; turnover scaled to it;
/// counts and the average check as they are).</param>
/// <param name="Mean">The average of the same months the same way.</param>
/// <param name="LastYear">The same month a year earlier the same way, or null when it is not stored.</param>
public sealed record OverviewFigureDto(decimal Current, decimal Usual, decimal? LastYear, decimal Mean);

/// <param name="Turnover">Dollars as stored for the month's period.</param>
/// <param name="WholeMonthTurnover">The same scaled to the whole month (equal for a whole month).</param>
public sealed record OverviewMonthDto(DateOnly Month, decimal Turnover, decimal WholeMonthTurnover, bool IsWholeMonth);

/// <param name="Base">The base turnover the drivers are measured against; <c>Current</c> is this month's.</param>
public sealed record OverviewDriversDto(decimal Base, decimal Current, IReadOnlyList<DriverDto> Growth,
    IReadOnlyList<DriverDto> Decline);

public sealed record DriverDto(string Key, string Name, string? Code, decimal Base, decimal Current, decimal Difference);

/// <param name="Usual">Dollars a whole month: the median of the compared months (R-23).</param>
/// <param name="MonthsBought">The compared months it bought in.</param>
public sealed record LostBuyerDto(string Key, string Name, string? Code, decimal Usual, IReadOnlyList<DateOnly> MonthsBought);

public sealed record NewBuyerDto(string Key, string Name, string? Code, decimal Turnover);
