namespace Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

/// <summary>
/// Spec reports/002 R-20 in dollars only. Months are 1–12. An index is the month's dollars over the year's monthly mean:
/// 1.25 and above is a strong month, 1.00 and above a month above the mean. With fewer than 12 whole stored months
/// <c>EnoughData</c> is false and the lists are empty.
/// </summary>
/// <param name="WholeMonths">How many whole stored months the indexes are made of (a running month is left out).</param>
/// <param name="FirstMonth">The first whole stored month (its first day); null when there is none.</param>
/// <param name="LastMonth">The last whole stored month (its first day); null when there is none.</param>
/// <param name="Overall">The index of every calendar month for the turnover of all products, January first.</param>
/// <param name="Soon">Seasonal products whose peak starts in one of the two months after the newest stored month,
/// highest peak first, at most 12; <c>SoonTotal</c> counts them all.</param>
public sealed record SeasonalityDto(
    bool EnoughData,
    int WholeMonths,
    DateOnly? FirstMonth,
    DateOnly? LastMonth,
    IReadOnlyList<decimal> Overall,
    IReadOnlyList<SeasonalProductDto> Soon,
    int SoonTotal,
    IReadOnlyList<SeasonalProductDto> Items,
    int Page,
    int PageSize,
    int Total);

/// <param name="Index">The index of every calendar month, January first.</param>
/// <param name="PeakFrom">The first of the two neighbouring months with the highest indexes (December–January wraps).</param>
/// <param name="PeakIndex">The average index of the two peak months.</param>
/// <param name="BuyBefore">The month before the peak starts: when to stock up.</param>
public sealed record SeasonalProductDto(string Key, string Name, string? Code, IReadOnlyList<decimal> Index,
    int PeakFrom, int PeakTo, decimal PeakIndex, int BuyBefore);
