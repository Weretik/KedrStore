using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.StockAnalysis.Shared.Input;

/// <summary>A paged stock list (S-23): the page, the search (002 I-3, I-4) and a group of the movement report.</summary>
public interface IStockListQuery : IInsightPageQuery
{
    string? Group { get; }
}

public sealed class StockListValidator : AbstractValidator<IStockListQuery>
{
    public const int GroupMaxLength = 300;

    public StockListValidator()
    {
        Include(new InsightPageValidator());
        RuleFor(x => x.Group).MaximumLength(GroupMaxLength)
            .WithMessage($"Група — не більше {GroupMaxLength} символів.");
    }
}
