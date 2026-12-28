namespace Sales.Application.Features.Employees.Queries.GetOneCEmployees;

/// <param name="SyncedAt">When 1C last sent the list; null before the first sync.</param>
public sealed record OneCEmployeeListDto(DateTimeOffset? SyncedAt, IReadOnlyList<OneCEmployeeItemDto> Items);

/// <param name="Id">The 1C code, text.</param>
public sealed record OneCEmployeeItemDto(string Id, string Name, string? Email, string? Phone);
