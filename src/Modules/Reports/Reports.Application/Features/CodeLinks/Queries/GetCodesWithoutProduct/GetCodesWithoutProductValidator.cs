using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.CodeLinks.Queries.GetCodesWithoutProduct;

public sealed class GetCodesWithoutProductValidator : AbstractValidator<GetCodesWithoutProductQuery>
{
    public GetCodesWithoutProductValidator() => Include(new InsightPageValidator());
}
