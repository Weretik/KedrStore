namespace Reports.Application.Features.StockAnalysis.Shared.Input;

/// <summary>A stock query of one month (S-23): any day of it; null takes the default month.</summary>
public interface IStockMonthQuery
{
    DateOnly? Month { get; }
}

public sealed class StockMonthValidator : AbstractValidator<IStockMonthQuery>
{
    public StockMonthValidator() =>
        RuleFor(x => x.Month)
            .Must(month => month is null || month.Value.Year is >= 2000 and <= 2100)
            .WithMessage("Місяць — у форматі РРРР-ММ.");
}
