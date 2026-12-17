using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

public sealed class GetSalesSeasonalityValidator : AbstractValidator<GetSalesSeasonalityQuery>
{
    public GetSalesSeasonalityValidator() => Include(new InsightPageValidator());
}
