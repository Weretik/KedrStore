namespace Sales.Application.Abstractions.Employees;

/// <summary>An employee as 1C sends it; the contacts are usually empty.</summary>
public sealed record OneCEmployeeDto(string? Id, string? Name, string? Email, string? Phone);
