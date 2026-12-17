using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.StockAnalysis.Shared.Data;

namespace Reports.Application.Features.CodeLinks.Queries.GetCodeLinks;

/// <summary>
/// S-8: the shared stock reads resolve every sales name (S-6); the unresolved ones get suggestions from the movement
/// names (codes with a movement row), then the search and the page.
/// </summary>
public sealed class GetCodeLinksHandler(IReadReportsDbContext db)
    : IQueryHandler<GetCodeLinksQuery, Result<CodeLinksPageDto>>
{
    public async ValueTask<Result<CodeLinksPageDto>> Handle(GetCodeLinksQuery query,
        CancellationToken cancellationToken)
    {
        var data = await StockDataLoader.LoadAsync(db, cancellationToken);
        var suggestions = new CodeSuggestions(data.Products.Values
            .Where(series => series.Movement.Any(cell => cell is not null))
            .Select(series => new MovementName(series.Code, series.Name, series.Group))
            .OrderBy(name => name.Code, StringComparer.Ordinal)
            .ToList());

        var rows = data.Unresolved
            .OrderByDescending(name => name.Dollars).ThenBy(name => name.Name, StringComparer.Ordinal)
            .Select(name => new UnlinkedNameDto(name.Name, name.Key, name.Months, name.LastMonth, name.Quantity,
                Math.Round(name.Dollars, 2), suggestions.For(name.Name)))
            .ToList();
        var summary = new CodeLinksSummaryDto(rows.Count,
            rows.Count(row => row.Suggestions.Count > 0 && row.Suggestions[0].Score >= CodeSuggestions.StrongScore),
            data.ResolvedNames);
        var chosen = rows.Where(row => InsightNames.Matches(query.Search, row.Name, null)).ToList();
        return Result.Success(new CodeLinksPageDto(summary, query.Page, query.PageSize, chosen.Count,
            InsightPaging.Page(chosen, query.Page, query.PageSize)));
    }
}
