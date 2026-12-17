namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

/// <summary>
/// Spec reports/002 R-19 in dollars only. Shares are percents (0–100, one decimal) of the period's turnover. <c>Subject</c> is «products» or
/// «buyers»; <c>Concentration</c> is given for buyers only. The page holds the rows of the chosen class that match the
/// search; the classes and the pareto curve are always over every row.
/// </summary>
/// <param name="From">The first month of the period (its first day).</param>
/// <param name="To">The last month of the period (its first day).</param>
/// <param name="LastYearTurnover">The turnover of the same months a year earlier; null without last year.</param>
public sealed record AbcDto(
    DateOnly From,
    DateOnly To,
    string Subject,
    bool HasLastYear,
    decimal Turnover,
    decimal? LastYearTurnover,
    IReadOnlyList<AbcClassDto> Classes,
    IReadOnlyList<AbcParetoPointDto> Pareto,
    AbcConcentrationDto? Concentration,
    IReadOnlyList<AbcRowDto> Items,
    int Page,
    int PageSize,
    int Total);

/// <param name="Class">A, B or C.</param>
public sealed record AbcClassDto(string Class, int Count, decimal Turnover, decimal Share);

/// <param name="CumulativeShare">The share of the rows from the first to this rank.</param>
public sealed record AbcParetoPointDto(int Rank, decimal CumulativeShare);

/// <param name="Rank">The place by turnover among every row of the period, from 1.</param>
/// <param name="LastYearClass">The class over the same months a year earlier; null when it did not sell then or there
/// is no last year.</param>
public sealed record AbcRowDto(int Rank, string Key, string Name, string? Code, string Class, decimal Turnover,
    decimal Share, decimal CumulativeShare, string? LastYearClass);

/// <param name="Top10Share">The share of the ten biggest buyers.</param>
/// <param name="Next40Share">The share of the next forty.</param>
/// <param name="RestShare">The share of all the others; <c>RestCount</c> is how many they are.</param>
/// <param name="LastYearTop10Share">The share of the ten biggest buyers of the same months a year earlier.</param>
public sealed record AbcConcentrationDto(decimal Top10Share, decimal Next40Share, decimal RestShare, int RestCount,
    decimal? LastYearTop10Share, IReadOnlyList<AbcTopBuyerDto> TopBuyers);

public sealed record AbcTopBuyerDto(string Key, string Name, string? Code, decimal Turnover, decimal Share);
