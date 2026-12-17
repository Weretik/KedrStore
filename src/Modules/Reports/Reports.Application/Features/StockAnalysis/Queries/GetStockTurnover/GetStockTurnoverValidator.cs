using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockTurnover;

public sealed class GetStockTurnoverValidator : AbstractValidator<GetStockTurnoverQuery>
{
    public GetStockTurnoverValidator()
    {
        Include(new StockMonthValidator());
        Include(new InsightPageValidator());
    }
}
