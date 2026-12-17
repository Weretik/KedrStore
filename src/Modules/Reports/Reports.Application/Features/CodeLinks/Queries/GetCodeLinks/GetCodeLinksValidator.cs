using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.CodeLinks.Queries.GetCodeLinks;

public sealed class GetCodeLinksValidator : AbstractValidator<GetCodeLinksQuery>
{
    public GetCodeLinksValidator() => Include(new InsightPageValidator());
}
