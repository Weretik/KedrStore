# 012 — 1C employees in the admin

**Module:** Sales (task runner in Host.Jobs). **Status:** accepted 2026-12-28 (the owner asked for it and chose design A). **Date:** 2026-12-28.

1C got the method `GetEmployees`. The admin shows the list as «Співробітники 1С» in «Система», and an administrator can make an admin user from an employee that has an email.

## Quality targets

[Quality targets](../../../architecture/overview/quality-targets.md) were read first: reads P95 1 s. Some dozens of rows, one read by an administrator now and then, one 1C call a night.

## Goal and boundaries

- **Given** the employees in 1C, **when** the task runs, **then** «Співробітники 1С» shows each one's code and name exactly as 1C sends them, and the contacts once 1C fills them.
- **Out of scope:** changing employees; the employee of an order (a separate change); making users without an administrator.

## Rules

- **EM-01. A copy.** The code is 1C's text («АндрПрих»), kept with its letter case. Nothing in the row is ours.
- **EM-02. Empty contacts** are normal and stored as none.
- **EM-03. Who is gone** from a non-empty answer is removed. An empty answer changes nothing; a row without a code stops the removal in that run.
- **EM-04. The answer's type.** The WSDL of 1C declares `Counterpartiess` for this method, but 1C sends `sEmployees`. `Generated/Reference.cs` holds the real type by hand; keep it when the file is generated again.
- **EM-05. Task.** «Співробітники з 1С» (`one-c-employees`, daily 04:30) has a schedule and «Запустити зараз», starts disabled, and is a part of «Повне оновлення з 1С» ([catalog/017](../../catalog/017-warehouses-and-stock/README.md) WS-07).
- **EM-06. A user from an employee.** The admin fills the existing form «Новий користувач» (`createStaffAccount`) with the employee's email and name; the administrator picks the role and sets the password. No new endpoint. The email is only a sign-in name and may not be a real mailbox: the system sends no letters, has no password recovery by email and no sign-in through Google, so whoever owns such a mailbox gets no access. Adding any of these later must first exclude such accounts.

## API

`getAdminOneCEmployees`, `GET api/admin/one-c-employees` → `{ syncedAt, items: [{ id, name, email, phone }] }`, by name. Access: `system.one-c-employees` (view only). A cheap signed-in call under the global soft limit.

## Data

Schema `sales`, additive migration `AddOneCEmployees`: `OneCEmployees` (`Id` PK, the 1C code; `Name`, `Email`, `Phone`, `SyncedAt`). Personal data of staff: names and work contacts, visible only with the right above and not written to logs. Rollback drops the table; the next run fills it again.

## File-role map

| Role | File |
| --- | --- |
| Domain | `Sales.Domain/Employees/` |
| 1C | port `Sales.Application/Abstractions/Employees/`, adapter `Sales.Infrastructure/Integrations/OneC/OneCEmployeeSource.cs` |
| Job | `Features/OneCSync/Jobs/SyncOneCEmployeesJob.cs`; runner `Host.Jobs/Tasks/Sales/EmployeesTaskRunner.cs` |
| Read | `Features/Employees/Queries/GetOneCEmployees/`, `Sales.Api/Endpoints/Employees/` |
| Data | `Persistence/Employees/`, migration `AddOneCEmployees` |

## Scenarios

- **SC-01 (EM-01–EM-03).** Added, changed, repeated, gone and code-less employees; an empty answer.
- **SC-02 (EM-04).** The real 1C answer is read through the SOAP client.
- **SC-03.** Anonymous 401, manager 403, administrator 200.

## Evidence

- Unit: `tests/UnitTests/Sales/Domain/OneCEmployeeTests.cs`. Integration: `tests/IntegrationTests/Sales/Employees/`.
