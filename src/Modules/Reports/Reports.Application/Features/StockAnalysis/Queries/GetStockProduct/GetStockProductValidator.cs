using Reports.Application.Features.StockAnalysis.Shared.Input;

namespace Reports.Application.Features.StockAnalysis.Queries.GetStockProduct;

public sealed class GetStockProductValidator : AbstractValidator<GetStockProductQuery>
{
    public GetStockProductValidator()
    {
        Include(new StockMonthValidator());
        RuleFor(x => x.Code).Must(code => StockCode.Create(code).IsSuccess)
            .WithMessage($"Код товару — лише цифри, до {StockCode.MaxLength}.");
    }
}
