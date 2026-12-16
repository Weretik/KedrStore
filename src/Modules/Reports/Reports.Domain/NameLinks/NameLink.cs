using Reports.Domain.Names;

namespace Reports.Domain.NameLinks;

/// <summary>
/// Which Admin product or client a report name stands for (spec reports/001 R-7, R-8). One link per kind and name
/// key, kept for every month. A link a person chose is manual: the automatic matching never replaces it. A buyer
/// that 1C does not send to the site yet can be marked «not in the Admin» (R-10): the mark has no target, and the
/// automatic matching turns it into a link once that client appears.
/// </summary>
public sealed class NameLink : BaseAuditableEntity<NameLinkId>, IAggregateRoot
{
    private NameLink() { }

    public NameLinkKind Kind { get; private set; }
    public string NameKey { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? TargetCode { get; private set; }
    public string? TargetName { get; private set; }
    public bool IsManual { get; private set; }

    /// <summary>R-10: a person marked the buyer as missing from the Admin because 1C does not send it.</summary>
    public bool NotInAdmin { get; private set; }

    public LinkTarget? Target => TargetCode is null ? null : LinkTarget.FromStorage(TargetCode, TargetName ?? string.Empty);

    /// <summary>R-7: the only Admin record whose name has the same key.</summary>
    public static DomainResult<NameLink> CreateAutomatic(NameLinkKind kind, ReportName name, LinkTarget target,
        DateTimeOffset now) => Create(kind, name, target, isManual: false, now);

    /// <summary>R-8: the record a person chose.</summary>
    public static DomainResult<NameLink> CreateManual(NameLinkKind kind, ReportName name, LinkTarget target,
        DateTimeOffset now) => Create(kind, name, target, isManual: true, now);

    /// <summary>R-10: a buyer that 1C does not send to the site; only buyers can be marked.</summary>
    public static DomainResult<NameLink> CreateNotInAdmin(NameLinkKind kind, ReportName name, DateTimeOffset now)
    {
        if (kind != NameLinkKind.Buyer)
            return NameLinkErrors.OnlyBuyerNotInAdmin();

        var link = new NameLink { Kind = kind, NameKey = name.Key, Name = name.Text, IsManual = true, NotInAdmin = true };
        link.MarkAsCreated(now);
        return link;
    }

    /// <summary>R-8: a person's choice replaces the automatic or an earlier manual link, and a mark.</summary>
    public void LinkByHand(LinkTarget target, DateTimeOffset now)
    {
        TargetCode = target.Code;
        TargetName = target.Name;
        IsManual = true;
        NotInAdmin = false;
        MarkAsUpdated(now);
    }

    /// <summary>R-10: a person marks the buyer as missing from the Admin; an earlier link is dropped.</summary>
    public DomainResult MarkNotInAdmin(DateTimeOffset now)
    {
        if (Kind != NameLinkKind.Buyer)
            return NameLinkErrors.OnlyBuyerNotInAdmin();
        if (NotInAdmin)
            return DomainResult.Success();

        TargetCode = null;
        TargetName = null;
        IsManual = true;
        NotInAdmin = true;
        MarkAsUpdated(now);
        return DomainResult.Success();
    }

    /// <summary>
    /// R-10: 1C now sends the marked client, so the automatic matching links it; the same row is kept, so no
    /// second link appears. Does nothing for a name that is not marked.
    /// </summary>
    public void LinkFoundClient(LinkTarget target, DateTimeOffset now)
    {
        if (!NotInAdmin)
            return;

        TargetCode = target.Code;
        TargetName = target.Name;
        IsManual = false;
        NotInAdmin = false;
        MarkAsUpdated(now);
    }

    private static DomainResult<NameLink> Create(NameLinkKind kind, ReportName name, LinkTarget target, bool isManual,
        DateTimeOffset now)
    {
        if (!Enum.IsDefined(kind))
            return NameLinkErrors.KindInvalid();

        var link = new NameLink
        {
            Kind = kind,
            NameKey = name.Key,
            Name = name.Text,
            TargetCode = target.Code,
            TargetName = target.Name,
            IsManual = isManual,
        };
        link.MarkAsCreated(now);
        return link;
    }
}
