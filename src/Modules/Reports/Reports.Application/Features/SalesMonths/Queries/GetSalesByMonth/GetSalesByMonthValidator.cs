namespace Reports.Application.Features.SalesMonths.Queries.GetSalesByMonth;

public sealed class GetSalesByMonthValidator : AbstractValidator<GetSalesByMonthQuery>
{
    public const int MaxPageSize = 100;

    public GetSalesByMonthValidator()
    {
        RuleFor(x => x.Product).MaximumLength(200).WithMessage("Пошук товару — не більше 200 символів.");
        RuleFor(x => x.BuyerKey).MaximumLength(ReportName.MaxLength).WithMessage("Задовга назва покупця.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Сторінка починається з 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize)
            .WithMessage($"На сторінці від 1 до {MaxPageSize} товарів.");
    }
}
