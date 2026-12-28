# 1C employees

**Static code check:** 2026-12-28. **Module:** Sales. **Consumer:** React Admin «Система» → «Співробітники 1С».

A copy of the 1C employee list: code, name, email, phone (spec [sales/012](../../specs/sales/012-one-c-employees/README.md)). They are not admin users; an administrator makes a user from one in [staff accounts](../identity/staff-accounts.md).

## Structure and relationships

[SyncOneCEmployeesJob](../../../../src/Modules/Sales/Sales.Application/Features/OneCSync/Jobs/SyncOneCEmployeesJob.cs) reads the list through [IOneCEmployeeSource](../../../../src/Modules/Sales/Sales.Application/Abstractions/Employees/IOneCEmployeeSource.cs), adds, updates and removes rows, and saves once; an empty answer changes nothing. The task «Співробітники з 1С» and «Повне оновлення з 1С» run it. [EmployeesEndpoints](../../../../src/Modules/Sales/Sales.Api/Endpoints/Employees/EmployeesEndpoints.cs) serves the list with `system.one-c-employees`.

## Code structure

```text
src/
├── Bootstrapper/Host.Jobs/Tasks/Sales/EmployeesTaskRunner.cs
└── Modules/Sales/
    ├── Sales.Domain/Employees/                        # OneCEmployee, its text ID, errors
    ├── Sales.Application/Abstractions/Employees/      # 1C port
    ├── Sales.Application/Features/Employees/          # the list
    ├── Sales.Application/Features/OneCSync/Jobs/      # the 1C job
    ├── Sales.Infrastructure/Integrations/OneC/OneCEmployeeSource.cs
    ├── Sales.Infrastructure/Persistence/Employees/
    └── Sales.Api/Endpoints/Employees/
```

## Structure diagram

```mermaid
flowchart LR
    T["Task «Співробітники з 1С»"] --> J["SyncOneCEmployeesJob"] --> S["OneCEmployeeSource → 1C"]
    J --> D["OneCEmployees"]
    A["Admin"] --> E["GET api/admin/one-c-employees"] --> D
```

## Tests

[OneCEmployeeTests](../../../../tests/UnitTests/Sales/Domain/OneCEmployeeTests.cs), [OneCEmployeesTests](../../../../tests/IntegrationTests/Sales/Employees/OneCEmployeesTests.cs), [OneCEmployeeSourceTests](../../../../tests/IntegrationTests/Sales/Employees/OneCEmployeeSourceTests.cs) (the real SOAP answer; no Docker).

Focused run: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~Sales.Employees"`.

## Related sources

[Client contract](../../architecture/integrations/one-c/client-contract.md) · [Customers](customers.md) · [Contract](../../contracts/openapi.json).
