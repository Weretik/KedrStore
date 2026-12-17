using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

public sealed class GetSalesAbcValidator : AbstractValidator<GetSalesAbcQuery>
{
    public GetSalesAbcValidator()
    {
        Include(new SalesPeriodValidator());
        Include(new InsightPageValidator());
        RuleFor(x => x.Subject).IsInEnum().WithMessage("Показати товари або покупців.");
        RuleFor(x => x.Class).IsInEnum().WithMessage("Клас — A, B або C.");
    }
}
