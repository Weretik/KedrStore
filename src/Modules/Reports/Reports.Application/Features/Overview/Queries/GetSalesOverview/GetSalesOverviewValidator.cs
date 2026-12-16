using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Overview.Queries.GetSalesOverview;

public sealed class GetSalesOverviewValidator : AbstractValidator<GetSalesOverviewQuery>
{
    public GetSalesOverviewValidator()
    {
        RuleFor(x => x.Month).NotEqual(default(DateOnly)).WithMessage("Виберіть місяць.");
        RuleFor(x => x.Base).IsInEnum().WithMessage("Порівняти із «зазвичай» або з минулим роком.");
    }
}
