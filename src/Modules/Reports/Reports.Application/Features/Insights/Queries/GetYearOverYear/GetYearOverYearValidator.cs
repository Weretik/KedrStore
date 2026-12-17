using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetYearOverYear;

public sealed class GetYearOverYearValidator : AbstractValidator<GetYearOverYearQuery>
{
    public GetYearOverYearValidator()
    {
        Include(new SalesPeriodValidator());
        Include(new InsightPageValidator());
        RuleFor(x => x.Subject).IsInEnum().WithMessage("Показати товари або покупців.");
        RuleFor(x => x.Group).IsInEnum().WithMessage("Група — зростання, падіння, нові або всі.");
    }
}
