using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockAbc;

public sealed class GetStockAbcValidator : AbstractValidator<GetStockAbcQuery>
{
    public GetStockAbcValidator()
    {
        Include(new StockMonthValidator());
        Include(new StockListValidator());
        RuleFor(x => x.Class).IsInEnum().WithMessage("Клас — A, B або C.");
        RuleFor(x => x.Stability).IsInEnum().WithMessage("Стабільність — рівно, скаче або рідко.");
    }
}
