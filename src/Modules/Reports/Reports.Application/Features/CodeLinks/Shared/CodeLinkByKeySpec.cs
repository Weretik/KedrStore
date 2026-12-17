namespace Reports.Application.Features.CodeLinks.Shared;

public sealed class CodeLinkByKeySpec : Specification<CodeLink>, ISingleResultSpecification<CodeLink>
{
    public CodeLinkByKeySpec(string key) => Query.Where(link => link.NameKey == key);
}
