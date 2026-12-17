using Reports.Domain.StockMonths;

namespace Reports.Domain.CodeLinks;

/// <summary>
/// S-10: a movement code a person marked «Не потрібен» (a stand, a catalogue), so the list of codes without an Admin
/// product leaves it out. Unmarking deletes the row.
/// </summary>
public sealed class HiddenStockCode : BaseAuditableEntity<HiddenStockCodeId>, IAggregateRoot
{
    private HiddenStockCode() { }

    public string Code { get; private set; } = null!;

    public static HiddenStockCode Create(StockCode code, DateTimeOffset now)
    {
        var hidden = new HiddenStockCode { Code = code.Value };
        hidden.MarkAsCreated(now);
        return hidden;
    }
}
