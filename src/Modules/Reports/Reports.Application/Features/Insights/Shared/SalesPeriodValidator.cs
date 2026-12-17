namespace Reports.Application.Features.Insights.Shared;

/// <summary>A query over a period of whole months (I-1); checked by <see cref="SalesPeriodValidator"/>.</summary>
public interface IInsightPeriodQuery
{
    /// <summary>Any day of the first month.</summary>
    DateOnly From { get; }

    /// <summary>Any day of the last month.</summary>
    DateOnly To { get; }
}

/// <summary>I-1: both ends given, the first month not after the last, at most <see cref="SalesPeriod.MaxMonths"/> months.</summary>
public sealed class SalesPeriodValidator : AbstractValidator<IInsightPeriodQuery>
{
    public SalesPeriodValidator()
    {
        RuleFor(x => x.From).NotEqual(default(DateOnly)).WithMessage("Виберіть початок періоду.");
        RuleFor(x => x.To).NotEqual(default(DateOnly)).WithMessage("Виберіть кінець періоду.");
        RuleFor(x => x).Must(x => SalesPeriod.MonthOf(x.From) <= SalesPeriod.MonthOf(x.To))
            .When(x => x.From != default && x.To != default)
            .OverridePropertyName("To").WithMessage("Кінець періоду не може бути раніше за початок.");
        RuleFor(x => x).Must(x => SalesPeriod.MonthCount(x.From, x.To) <= SalesPeriod.MaxMonths)
            .When(x => x.From != default && x.To != default)
            .OverridePropertyName("To").WithMessage($"Період — не більше {SalesPeriod.MaxMonths} місяців.");
    }
}
