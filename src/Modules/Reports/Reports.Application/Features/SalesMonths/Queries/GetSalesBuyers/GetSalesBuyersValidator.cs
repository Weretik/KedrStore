namespace Reports.Application.Features.SalesMonths.Queries.GetSalesBuyers;

public sealed class GetSalesBuyersValidator : AbstractValidator<GetSalesBuyersQuery>
{
    public const int MaxLimit = 100;

    public GetSalesBuyersValidator()
    {
        RuleFor(x => x.Search).MaximumLength(200).WithMessage("Пошук покупця — не більше 200 символів.");
        RuleFor(x => x.Limit).InclusiveBetween(1, MaxLimit).WithMessage($"Від 1 до {MaxLimit} покупців.");
    }
}
