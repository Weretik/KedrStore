namespace Reports.Domain.StockMonths.Rows;

/// <summary>
/// One product of the movement report as the file lists it (S-1): code, name, the group header above it, and the
/// quantities at the start, in, out and at the end of the period; a number may be negative.
/// </summary>
public readonly record struct StockRowData(
    StockCode Code,
    string Name,
    string? Group,
    decimal Start,
    decimal In,
    decimal Out,
    decimal End)
{
    /// <summary>S-3: any of the four quantities is below zero.</summary>
    public bool IsNegative => Start < 0 || In < 0 || Out < 0 || End < 0;
}
