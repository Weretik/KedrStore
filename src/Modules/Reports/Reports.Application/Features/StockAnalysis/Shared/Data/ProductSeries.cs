namespace Reports.Application.Features.StockAnalysis.Shared.Data;

/// <summary>One month of the movement report for one code: start, in, out and end.</summary>
public readonly record struct MovementCell(decimal Start, decimal In, decimal Out, decimal End);

/// <summary>
/// One 1C code over the timeline (spec reports/003 S-6): sold quantity (every line resolved to the code), dollars and
/// the quantity of the dollar lines (for the price, S-7), and the movement row of each stored month (null when the
/// month has no row for the code).
/// </summary>
public sealed class ProductSeries
{
    public ProductSeries(string code, int months)
    {
        Code = code;
        Sold = new decimal[months];
        Dollars = new decimal[months];
        DollarQuantity = new decimal[months];
        Movement = new MovementCell?[months];
    }

    public string Code { get; }

    /// <summary>The name and group of the newest movement row; the newest sales name when the code has no movement.</summary>
    public string Name { get; internal set; } = string.Empty;
    public string? Group { get; internal set; }

    public decimal[] Sold { get; }
    public decimal[] Dollars { get; }
    public decimal[] DollarQuantity { get; }
    public MovementCell?[] Movement { get; }

    /// <summary>The month a movement name was taken from, so the newest one wins.</summary>
    internal int NamedAt { get; set; } = -1;
}
