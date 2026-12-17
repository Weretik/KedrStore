using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetYearOverYear;

/// <summary>
/// R-17: the period against the same months last year, in dollars. Without a stored base month
/// (<c>Period.HasLastYear</c> false) only the current turnover is given and every list is empty. The totals, the
/// summary and the top lists cover every row; the search and the group narrow only <c>Rows</c> and <c>Total</c>.
/// </summary>
/// <param name="Subject"><c>products</c> or <c>buyers</c>.</param>
/// <param name="Group"><c>growth</c>, <c>decline</c>, <c>new</c> or <c>all</c>: what <c>Rows</c> lists.</param>
/// <param name="TopGrowth">The growth rows with the biggest difference, at most 8.</param>
/// <param name="TopDecline">The decline rows with the biggest fall, at most 8.</param>
/// <param name="Rows">The page of the chosen group, the biggest change either way first.</param>
public sealed record YearOverYearDto(
    SalesPeriodDto Period,
    string Subject,
    string Group,
    YearOverYearTurnoverDto Turnover,
    YearOverYearSummaryDto Summary,
    IReadOnlyList<YearOverYearRowDto> TopGrowth,
    IReadOnlyList<YearOverYearRowDto> TopDecline,
    IReadOnlyList<YearOverYearRowDto> Rows,
    int Page,
    int PageSize,
    int Total);

/// <param name="Base">Last year's dollars of the same months; null without last year.</param>
/// <param name="Percent">The difference in percent of the base; null without last year or when the base is zero.</param>
public sealed record YearOverYearTurnoverDto(decimal Current, decimal? Base, decimal? Difference, decimal? Percent);

public sealed record YearOverYearSummaryDto(YearOverYearGroupDto Growth, YearOverYearGroupDto Decline,
    YearOverYearGroupDto New);

/// <param name="Difference">The sum of the group's differences.</param>
public sealed record YearOverYearGroupDto(int Count, decimal Difference);

/// <param name="Code">The linked Admin product or client code, or null.</param>
/// <param name="Percent">Null when the base is zero.</param>
/// <param name="Months">Every month of the period with the same month last year, for the small bars.</param>
public sealed record YearOverYearRowDto(string Key, string Name, string? Code, decimal Base, decimal Current,
    decimal Difference, decimal? Percent, IReadOnlyList<YearOverYearMonthDto> Months);

/// <param name="Month">The month of the period; <c>Base</c> is the same month a year earlier.</param>
public sealed record YearOverYearMonthDto(DateOnly Month, decimal Base, decimal Current);
