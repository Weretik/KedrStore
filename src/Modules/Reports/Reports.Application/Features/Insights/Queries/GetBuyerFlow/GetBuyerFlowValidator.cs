using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetBuyerFlow;

public sealed class GetBuyerFlowValidator : AbstractValidator<GetBuyerFlowQuery>
{
    public const int DefaultLostAfter = 3;
    public const int MinLostAfter = 2;
    public const int MaxLostAfter = 12;

    public GetBuyerFlowValidator()
    {
        Include(new SalesPeriodValidator());
        Include(new InsightPageValidator());
        RuleFor(x => x.LostAfter).InclusiveBetween(MinLostAfter, MaxLostAfter)
            .WithMessage($"Покупець втрачений після {MinLostAfter}–{MaxLostAfter} місяців без покупок.");
        RuleFor(x => x.Group).IsInEnum().WithMessage("Група — нові, повернулися, втрачені або постійні.");
    }
}
