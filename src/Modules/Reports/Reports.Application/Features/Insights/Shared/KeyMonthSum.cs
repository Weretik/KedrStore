namespace Reports.Application.Features.Insights.Shared;

/// <summary>
/// I-6: one product or buyer in one month, as a grouped read gives it: its name (the stored text of that month) and its
/// dollars (spec reports/002: hryvnia lines are left out before grouping).
/// </summary>
public sealed record KeyMonthSum(DateOnly Month, string Key, string Name, decimal Dollars);
