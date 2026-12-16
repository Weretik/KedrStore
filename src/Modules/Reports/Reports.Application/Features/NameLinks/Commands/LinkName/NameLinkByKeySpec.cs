namespace Reports.Application.Features.NameLinks.Commands.LinkName;

public sealed class NameLinkByKeySpec : Specification<NameLink>, ISingleResultSpecification<NameLink>
{
    public NameLinkByKeySpec(NameLinkKind kind, string key) =>
        Query.Where(link => link.Kind == kind && link.NameKey == key);
}
