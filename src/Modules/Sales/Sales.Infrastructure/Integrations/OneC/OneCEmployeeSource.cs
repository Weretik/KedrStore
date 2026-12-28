using BuildingBlocks.Integrations.OneC.Factory;
using Sales.Application.Abstractions.Employees;

namespace Sales.Infrastructure.Integrations.OneC;

public sealed class OneCEmployeeSource(OneCSoapClientFactory factory) : IOneCEmployeeSource
{
    public async Task<IReadOnlyList<OneCEmployeeDto>> GetEmployeesAsync(CancellationToken cancellationToken)
    {
        var client = factory.Create();
        var response = await client.GetEmployeesAsync();

        return (response?.@return ?? [])
            .Select(row => new OneCEmployeeDto(row.EmployeeId, row.EmployeeName, row.Email, row.Phone))
            .ToArray();
    }
}
