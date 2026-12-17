namespace Reports.Application.Features.CodeLinks.Shared;

public sealed class HiddenStockCodeSpec : Specification<HiddenStockCode>, ISingleResultSpecification<HiddenStockCode>
{
    public HiddenStockCodeSpec(string code) => Query.Where(hidden => hidden.Code == code);
}
