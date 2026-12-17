using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockDiscrepancies;

public sealed class GetStockDiscrepanciesValidator : AbstractValidator<GetStockDiscrepanciesQuery>
{
    public GetStockDiscrepanciesValidator()
    {
        Include(new StockMonthValidator());
        Include(new StockListValidator());
        RuleFor(x => x.Direction).IsInEnum().WithMessage("Напрям — усі, розхід більший або продано більше.");
    }
}
