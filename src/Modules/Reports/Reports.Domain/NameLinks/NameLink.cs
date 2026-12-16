using Reports.Domain.Names;

namespace Reports.Domain.NameLinks;

/// <summary>
/// Which Admin product or client a report name stands for (spec reports/001 R-7, R-8). One link per kind and name
/// key, kept for every month. A link a person chose is manual: the automatic matching never replaces it.
/// </summary>
public sealed class NameLink : BaseAuditableEntity<NameLinkId>, IAggregateRoot
{
    private NameLink() { }

    public NameLinkKind Kind { get; private set; }
    public string NameKey { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string TargetCode { get; private set; } = null!;
    public string TargetName { get; private set; } = null!;
    public bool IsManual { get; private set; }

    public LinkTarget Target => LinkTarget.FromStorage(TargetCode, TargetName);

    /// <summary>R-7: the only Admin record whose name has the same key.</summary>
    public static DomainResult<NameLink> CreateAutomatic(NameLinkKind kind, ReportName name, LinkTarget target,
        DateTimeOffset now) => Create(kind, name, target, isManual: false, now);

    /// <summary>R-8: the record a person chose.</summary>
    public static DomainResult<NameLink> CreateManual(NameLinkKind kind, ReportName name, LinkTarget target,
        DateTimeOffset now) => Create(kind, name, target, isManual: true, now);

    /// <summary>R-8: a person's choice replaces the automatic or an earlier manual link.</summary>
    public void LinkByHand(LinkTarget target, DateTimeOffset now)
    {
        TargetCode = target.Code;
        TargetName = target.Name;
        IsManual = true;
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
