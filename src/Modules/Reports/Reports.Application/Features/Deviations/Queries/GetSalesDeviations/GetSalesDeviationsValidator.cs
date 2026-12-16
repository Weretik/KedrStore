using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

public sealed class GetSalesDeviationsValidator : AbstractValidator<GetSalesDeviationsQuery>
{
    public const int DefaultThreshold = 30;
    public const int MinThreshold = 5;
    public const int MaxThreshold = 300;

    public GetSalesDeviationsValidator()
    {
        RuleFor(x => x.Month).NotEqual(default(DateOnly)).WithMessage("Виберіть місяць.");
        RuleFor(x => x.Threshold).InclusiveBetween(MinThreshold, MaxThreshold)
            .WithMessage($"Поріг — від {MinThreshold} до {MaxThreshold} %.");
        RuleFor(x => x.Measure).IsInEnum().WithMessage("Показник — кількість або оборот.");
        RuleFor(x => x.Subject).IsInEnum().WithMessage("Показати товари або покупців.");
        RuleFor(x => x.Base).IsInEnum().WithMessage("Порівняти із «зазвичай» або з минулим роком.");
    }
}
