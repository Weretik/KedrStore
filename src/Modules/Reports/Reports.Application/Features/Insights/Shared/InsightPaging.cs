namespace Reports.Application.Features.Insights.Shared;

/// <summary>Spec reports/002 I-4: lists page in memory over the grouped rows; 25, 50 or 100 rows a page.</summary>
public static class InsightPaging
{
    public const int DefaultPageSize = 50;
    public static readonly IReadOnlyList<int> PageSizes = [25, 50, 100];

    public static IReadOnlyList<T> Page<T>(IEnumerable<T> rows, int page, int pageSize) =>
        rows.Skip((page - 1) * pageSize).Take(pageSize).ToList();
}

/// <summary>A query with a search and a page (I-3, I-4); checked by <see cref="InsightPageValidator"/>.</summary>
public interface IInsightPageQuery
{
    string? Search { get; }
    int Page { get; }
    int PageSize { get; }
}

public sealed class InsightPageValidator : AbstractValidator<IInsightPageQuery>
{
    public InsightPageValidator()
    {
        RuleFor(x => x.Search).MaximumLength(InsightNames.SearchMaxLength)
            .WithMessage($"Пошук — не більше {InsightNames.SearchMaxLength} символів.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Сторінка починається з 1.");
        RuleFor(x => x.PageSize).Must(size => InsightPaging.PageSizes.Contains(size))
            .WithMessage("На сторінці 25, 50 або 100 рядків.");
    }
}
