using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockSummary;

public sealed class GetStockSummaryValidator : AbstractValidator<GetStockSummaryQuery>
{
    public GetStockSummaryValidator() => Include(new StockMonthValidator());
}
