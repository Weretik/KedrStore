using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.CodeLinks.Queries.GetCodeLinks;

/// <summary>
/// Spec reports/003 S-8 «Зіставлення → Продажі без пари»: the sales names without a 1C code, by dollars, with up to
/// three movement names that look alike.
/// </summary>
public sealed record GetCodeLinksQuery(string? Search = null, int Page = 1, int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<CodeLinksPageDto>>, IInsightPageQuery;
