using Reports.Domain.Names;
using Reports.Domain.StockMonths;

namespace Reports.Domain.CodeLinks;

/// <summary>
/// A person's decision about a sales product name for the stock analysis (spec reports/003 S-6, S-9): the 1C code it
/// sells under, or «Не товар» (no code). It wins over the product link and the same name in the movement; removing it
/// deletes the row. One link per name key.
/// </summary>
public sealed class CodeLink : BaseAuditableEntity<CodeLinkId>, IAggregateRoot
{
    private CodeLink() { }

    public string NameKey { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Code { get; private set; }
    public bool NotProduct { get; private set; }

    public static CodeLink LinkTo(ReportName name, StockCode code, DateTimeOffset now)
    {
        var link = new CodeLink { NameKey = name.Key, Name = name.Text, Code = code.Value };
        link.MarkAsCreated(now);
        return link;
    }

    public static CodeLink MarkNotProduct(ReportName name, DateTimeOffset now)
    {
        var link = new CodeLink { NameKey = name.Key, Name = name.Text, NotProduct = true };
        link.MarkAsCreated(now);
        return link;
    }

    /// <summary>S-9: the code replaces an earlier code or «Не товар».</summary>
    public void Relink(StockCode code, DateTimeOffset now)
    {
        if (Code == code.Value && !NotProduct)
            return;
        Code = code.Value;
        NotProduct = false;
        MarkAsUpdated(now);
    }

    /// <summary>S-9: «Не товар» replaces an earlier code.</summary>
    public void SetNotProduct(DateTimeOffset now)
    {
        if (NotProduct)
            return;
        Code = null;
        NotProduct = true;
        MarkAsUpdated(now);
    }
}
