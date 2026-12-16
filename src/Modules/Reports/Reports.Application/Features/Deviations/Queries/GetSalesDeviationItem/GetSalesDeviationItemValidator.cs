using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviationItem;

public sealed class GetSalesDeviationItemValidator : AbstractValidator<GetSalesDeviationItemQuery>
{
    public GetSalesDeviationItemValidator()
    {
        RuleFor(x => x.Month).NotEqual(default(DateOnly)).WithMessage("Виберіть місяць.");
        RuleFor(x => x.Key).NotEmpty().WithMessage("Виберіть товар або покупця.")
            .MaximumLength(ReportName.MaxLength).WithMessage("Назва задовга.");
        RuleFor(x => x.Subject).IsInEnum().WithMessage("Показати товари або покупців.");
        RuleFor(x => x.Measure).IsInEnum().WithMessage("Показник — кількість або оборот.");
        RuleFor(x => x.Base).IsInEnum().WithMessage("Порівняти із «зазвичай» або з минулим роком.");
    }
}
