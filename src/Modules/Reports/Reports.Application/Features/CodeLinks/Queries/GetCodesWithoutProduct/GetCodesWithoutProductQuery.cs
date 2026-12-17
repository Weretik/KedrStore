using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.CodeLinks.Queries.GetCodesWithoutProduct;

/// <summary>
/// Spec reports/003 S-10 «Зіставлення → Коди без товару»: movement codes the Admin catalog does not have, newest first,
/// without the codes marked «Не потрібен».
/// </summary>
public sealed record GetCodesWithoutProductQuery(
    string? Search = null,
    int Page = 1,
    int PageSize = InsightPaging.DefaultPageSize)
    : IQuery<Result<CodesWithoutProductPageDto>>, IInsightPageQuery;

/// <param name="Hidden">Codes without a product marked «Не потрібен» (left out of the rows).</param>
public sealed record CodesWithoutProductPageDto(int Page, int PageSize, int Total, int Hidden,
    IReadOnlyList<CodeWithoutProductDto> Rows);

/// <param name="FirstMonth">The first stored movement month with the code.</param>
/// <param name="StockNow">The end of the newest stored movement month (a running month included); 0 without a row there.</param>
public sealed record CodeWithoutProductDto(string Code, string Name, string? Group, DateOnly FirstMonth,
    decimal StockNow);
