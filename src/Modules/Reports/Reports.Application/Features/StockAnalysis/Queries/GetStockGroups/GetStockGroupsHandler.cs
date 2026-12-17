namespace Reports.Application.Features.StockAnalysis.Queries.GetStockGroups;

/// <summary>
/// S-22: one projection of (code, month, group) over every stored movement row; each code counts in the group of its
/// newest row, rows without a group are left out. Sorted by name.
/// </summary>
public sealed class GetStockGroupsHandler(IReadReportsDbContext db)
    : IQueryHandler<GetStockGroupsQuery, Result<IReadOnlyList<StockGroupDto>>>
{
    public async ValueTask<Result<IReadOnlyList<StockGroupDto>>> Handle(GetStockGroupsQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await db.StockRows.AsNoTracking()
            .Select(row => new { row.Code, row.Month, row.Group })
            .ToListAsync(cancellationToken);
        IReadOnlyList<StockGroupDto> groups = rows.GroupBy(row => row.Code, StringComparer.Ordinal)
            .Select(code => code.MaxBy(row => row.Month)!.Group)
            .Where(group => group is not null)
            .GroupBy(group => group!, StringComparer.Ordinal)
            .Select(group => new StockGroupDto(group.Key, group.Count()))
            .OrderBy(group => group.Group, StringComparer.CurrentCulture)
            .ToList();
        return Result.Success(groups);
    }
}
