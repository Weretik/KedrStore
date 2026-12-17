using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetSlowStock;

public sealed class GetSlowStockValidator : AbstractValidator<GetSlowStockQuery>
{
    public GetSlowStockValidator()
    {
        Include(new StockMonthValidator());
        Include(new StockListValidator());
        RuleFor(x => x.Mode).IsInEnum().WithMessage("Показати «без продажів» або «запас більше року».");
        RuleFor(x => x.MinMonths).Must(months => months is 3 or 6 or 12)
            .WithMessage("Без продажів — 3, 6 або 12 місяців.");
    }
}
