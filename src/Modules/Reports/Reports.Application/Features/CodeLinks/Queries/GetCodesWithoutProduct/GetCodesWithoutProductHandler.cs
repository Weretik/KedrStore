using Reports.Application.Features.Insights.Shared;
using Reports.Application.Features.NameLinks.Shared;

namespace Reports.Application.Features.CodeLinks.Queries.GetCodesWithoutProduct;

/// <summary>
/// S-10: one projection of the movement rows, one read of every Admin product through the product name directory
/// (never one call per code) and the hidden codes; the rest is in memory.
/// </summary>
public sealed class GetCodesWithoutProductHandler(IReadReportsDbContext db, NameDirectories directories)
    : IQueryHandler<GetCodesWithoutProductQuery, Result<CodesWithoutProductPageDto>>
{
    public async ValueTask<Result<CodesWithoutProductPageDto>> Handle(GetCodesWithoutProductQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await db.StockRows.AsNoTracking()
            .Select(row => new { row.Code, row.Month, row.Name, row.Group, row.End })
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
            return Result.Success(new CodesWithoutProductPageDto(query.Page, query.PageSize, 0, 0, []));

        var products = (await directories.For(NameLinkKind.Product).ListAllAsync(cancellationToken))
            .Select(entry => StockCode.Create(entry.Code))
            .Where(code => code.IsSuccess)
            .Select(code => code.Value.Value)
            .ToHashSet(StringComparer.Ordinal);
        var hidden = (await db.HiddenStockCodes.AsNoTracking().Select(code => code.Code).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);
        var newest = rows.Max(row => row.Month);

        var missing = rows.Where(row => !products.Contains(row.Code))
            .GroupBy(row => row.Code, StringComparer.Ordinal)
            .Select(code =>
            {
                var last = code.MaxBy(row => row.Month)!;
                return new CodeWithoutProductDto(code.Key, last.Name, last.Group, code.Min(row => row.Month),
                    last.Month == newest ? last.End : 0m);
            })
            .ToList();
        var shown = missing.Where(code => !hidden.Contains(code.Code))
            .Where(code => InsightNames.Matches(query.Search, code.Name, code.Code))
            .OrderByDescending(code => code.FirstMonth).ThenBy(code => code.Name, StringComparer.Ordinal)
            .ToList();
        return Result.Success(new CodesWithoutProductPageDto(query.Page, query.PageSize, shown.Count,
            missing.Count(code => hidden.Contains(code.Code)), InsightPaging.Page(shown, query.Page, query.PageSize)));
    }
}
