using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockPurchases;

public sealed class GetStockPurchasesValidator : AbstractValidator<GetStockPurchasesQuery>
{
    public GetStockPurchasesValidator()
    {
        Include(new StockMonthValidator());
        Include(new StockListValidator());
        RuleFor(x => x.Kind).IsInEnum().WithMessage("Показати «перекупили», «не докупили» або «під замовлення».");
    }
}
