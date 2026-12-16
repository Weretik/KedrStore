using Reports.Domain.Names;

namespace Reports.Domain.SalesMonths.Lines;

/// <summary>
/// How much of one product one buyer took in a month and for what turnover. Only <see cref="SalesMonth"/> creates
/// lines; the month is copied onto the line so reports group lines by month without a join.
/// </summary>
public sealed class SalesLine : BaseEntity<SalesLineId>
{
    public const int CurrencyMaxLength = 3;

    private SalesLine() { }

    public DateOnly Month { get; private set; }
    public string BuyerName { get; private set; } = null!;
    public string BuyerKey { get; private set; } = null!;
    public string ProductName { get; private set; } = null!;
    public string ProductKey { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public decimal Turnover { get; private set; }
    public CurrencyCode Currency { get; private set; }

    internal static SalesLine Create(DateOnly month, SalesLineData data) => new()
    {
        Month = month,
        BuyerName = data.Buyer.Text,
        BuyerKey = data.Buyer.Key,
        ProductName = data.Product.Text,
        ProductKey = data.Product.Key,
        Quantity = data.Quantity,
        Turnover = data.Turnover,
        Currency = data.Currency,
    };

    public ReportName Buyer => ReportName.FromStorage(BuyerName, BuyerKey);
    public ReportName Product => ReportName.FromStorage(ProductName, ProductKey);
}
