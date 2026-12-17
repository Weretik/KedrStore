namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

public sealed class GetSalesAbcValidator : AbstractValidator<GetSalesAbcQuery>
{
    public const int DefaultPageSize = 50;
    public static readonly int[] PageSizes = [25, 50, 100];

    public GetSalesAbcValidator()
    {
        RuleFor(x => x.From).NotEqual(default(DateOnly)).WithMessage("Виберіть перший місяць періоду.");
        RuleFor(x => x.To).NotEqual(default(DateOnly)).WithMessage("Виберіть останній місяць періоду.");
        RuleFor(x => x).Must(x => AbcPeriod.MonthCount(x.From, x.To) >= 1)
            .When(x => x.From != default && x.To != default)
            .WithMessage("Перший місяць періоду не може бути пізніше за останній.");
        RuleFor(x => x).Must(x => AbcPeriod.MonthCount(x.From, x.To) <= AbcPeriod.MaxMonths)
            .When(x => x.From != default && x.To != default)
            .WithMessage($"Період — не більше {AbcPeriod.MaxMonths} місяців.");
        RuleFor(x => x.Subject).IsInEnum().WithMessage("Показати товари або покупців.");
        RuleFor(x => x.Class).IsInEnum().WithMessage("Клас — A, B або C.");
        RuleFor(x => x.Search).MaximumLength(200).WithMessage("Пошук — не більше 200 символів.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Сторінка починається з 1.");
        RuleFor(x => x.PageSize).Must(size => PageSizes.Contains(size))
            .WithMessage("На сторінці 25, 50 або 100 рядків.");
    }
}
