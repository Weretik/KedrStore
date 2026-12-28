namespace Sales.Application.Features.Employees.Queries.GetOneCEmployees;

/// <summary>The employees 1C last sent, by name (spec sales/012 SC-01).</summary>
public sealed record GetOneCEmployeesQuery : IQuery<Result<OneCEmployeeListDto>>;
