namespace Sales.Application.Abstractions.Employees;

public interface IOneCEmployeeSource
{
    /// <summary>The full employee list of 1C.</summary>
    Task<IReadOnlyList<OneCEmployeeDto>> GetEmployeesAsync(CancellationToken cancellationToken);
}
