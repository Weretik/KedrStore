namespace Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

public sealed class GetSalesSeasonalityValidator : AbstractValidator<GetSalesSeasonalityQuery>
{
    public const int DefaultPageSize = 50;
    public static readonly int[] PageSizes = [25, 50, 100];

    public GetSalesSeasonalityValidator()
    {
        RuleFor(x => x.Search).MaximumLength(200).WithMessage("Пошук — не більше 200 символів.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Сторінка починається з 1.");
        RuleFor(x => x.PageSize).Must(size => PageSizes.Contains(size))
            .WithMessage("На сторінці 25, 50 або 100 рядків.");
    }
}
