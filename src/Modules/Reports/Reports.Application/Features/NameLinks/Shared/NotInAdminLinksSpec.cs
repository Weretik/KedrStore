namespace Reports.Application.Features.NameLinks.Shared;

/// <summary>R-10: the buyers a person marked as missing from the Admin, for the automatic matching to look up again.</summary>
public sealed class NotInAdminLinksSpec : Specification<NameLink>
{
    public NotInAdminLinksSpec() =>
        Query.Where(link => link.Kind == NameLinkKind.Buyer && link.NotInAdmin);
}
