namespace Reports.Domain.NameLinks;

/// <summary>What a report name stands for: an Admin product or an Admin client (1C counterparty).</summary>
public enum NameLinkKind
{
    Product = 1,
    Buyer = 2,
}
