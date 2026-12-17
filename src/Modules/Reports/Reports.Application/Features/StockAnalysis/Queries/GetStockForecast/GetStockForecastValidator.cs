using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;

public sealed class GetStockForecastValidator : AbstractValidator<GetStockForecastQuery>
{
    public GetStockForecastValidator()
    {
        Include(new StockMonthValidator());
        Include(new StockListValidator());
        RuleFor(x => x.Cover).InclusiveBetween(1, ForecastCalculator.ForecastMonths)
            .WithMessage("Тримати запас — від 1 до 3 місяців.");
    }
}
