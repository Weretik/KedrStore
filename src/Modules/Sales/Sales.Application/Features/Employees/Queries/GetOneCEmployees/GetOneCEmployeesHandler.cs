namespace Sales.Application.Features.Employees.Queries.GetOneCEmployees;

/// <summary>1C has some dozens of employees, so the list has no paging (database rules 1.4).</summary>
public sealed class GetOneCEmployeesHandler(IReadSalesDbContext db)
    : IQueryHandler<GetOneCEmployeesQuery, Result<OneCEmployeeListDto>>
{
    public async ValueTask<Result<OneCEmployeeListDto>> Handle(GetOneCEmployeesQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await db.OneCEmployees.AsNoTracking()
            .OrderBy(employee => employee.Name).ThenBy(employee => employee.Id)
            .Select(employee => new { employee.Id, employee.Name, employee.Email, employee.Phone, employee.SyncedAt })
            .ToListAsync(cancellationToken);

        return Result.Success(new OneCEmployeeListDto(
            rows.Count == 0 ? null : rows.Max(row => row.SyncedAt),
            rows.Select(row => new OneCEmployeeItemDto(row.Id.Value, row.Name, row.Email, row.Phone)).ToArray()));
    }
}
