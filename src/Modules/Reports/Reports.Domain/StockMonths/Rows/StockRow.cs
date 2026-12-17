namespace Reports.Domain.StockMonths.Rows;

/// <summary>
/// One product of a stored movement month. Only <see cref="StockMonth"/> creates rows; the month is copied onto the row
/// so the analysis reads rows by code and month without a join.
/// </summary>
public sealed class StockRow : BaseEntity<StockRowId>
{
    public const int NameMaxLength = 300;

    private StockRow() { }

    public DateOnly Month { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Group { get; private set; }
    public decimal Start { get; private set; }
    public decimal In { get; private set; }
    public decimal Out { get; private set; }
    public decimal End { get; private set; }

    internal static StockRow Create(DateOnly month, StockRowData data) => new()
    {
        Month = month,
        Code = data.Code.Value,
        Name = Cut(data.Name.Trim()),
        Group = string.IsNullOrWhiteSpace(data.Group) ? null : Cut(data.Group.Trim()),
        Start = data.Start,
        In = data.In,
        Out = data.Out,
        End = data.End,
    };

    private static string Cut(string text) => text.Length <= NameMaxLength ? text : text[..NameMaxLength];
}
