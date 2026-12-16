using Reports.Domain.Names;

namespace Reports.Domain.SalesMonths.Lines;

/// <summary>One product of one buyer as the report lists it: what <see cref="SalesMonth"/> is made from.</summary>
public readonly record struct SalesLineData(
    ReportName Buyer,
    ReportName Product,
    decimal Quantity,
    decimal Turnover,
    CurrencyCode Currency);
