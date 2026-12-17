namespace Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;

public sealed class GetBuyerSuggestionsValidator : AbstractValidator<GetBuyerSuggestionsQuery>
{
    public GetBuyerSuggestionsValidator()
    {
        RuleFor(x => x.Buyer).NotEmpty().WithMessage("Виберіть покупця.")
            .MaximumLength(ReportName.MaxLength).WithMessage("Задовга назва покупця.");
    }
}
