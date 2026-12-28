# 011 — Delivery date and employee of a 1C order

- **Module:** Sales. **Consumer:** React Admin (kedr-web, same branch `feat/order-delivery-date-employee`); the site and the mobile app do not change
- **Status:** implemented 2026-12-28 (owner request 2026-12-28)

## Goal and scope

1C added two fields to `CreateSiteRequest` (owner's 1C spec v4.0, WSDL exported 2026-12-28): `DeliveryDate` and `EmployeeId`, both required by the schema. Given a manager at checkout, when they pick a delivery date, then the 1C order gets it in «Дата дост.»; every order also names a 1C employee.

**Out of scope:** the employee of the signed-in user (a base employee is sent until sign-in and employees are linked, the owner decides later); a delivery date on the site or in the mobile app; a date saved in a draft.

## Rules

- **R-01.** A workspace checkout may carry `deliveryDate` (a calendar day, `yyyy-MM-dd`). It is optional and has no default. A day before today in Kyiv answers 400 `sales.order.delivery_date_in_past`. Both orders of a split checkout get the same date. The order detail returns it. Site orders, `POST /api/admin/orders` and the mobile app send none.
- **R-02.** Every order goes to 1C with the employee from `Sales:OneCOrderEmployee:DefaultEmployeeId`, read at the moment of sending, so an order refused before the setting was filled goes right after a retry. While the setting is empty the field is empty and 1C refuses the order.
- **R-03.** On the wire both fields follow `Items`. The WSDL declares `DeliveryDate` as a required nillable string: it is `yyyy-MM-dd` or `xsi:nil="true"`. `EmployeeId` is a required string.
- **R-04.** The date is part of the checkout's request hash, and a request without a date keeps the hash it had before this change, so a retry started on the previous release is still a replay.

## Scenarios

| ID | Scenario | Evidence |
| --- | --- | --- |
| **SC-01** (R-01) | A mixed checkout with a date: both orders return it; no date stays null; a past date is refused. | `OrderCheckoutTests`, `WorkspaceCheckoutSplitPostgresTests` (Docker) |
| **SC-02** (R-01, R-03) | The order is sent with its date as `yyyy-MM-dd` after `Items`; without one the element is nil. | `SendOrderToOneCHandlerTests`, `SalesOneCWriteClientTests` |
| **SC-03** (R-02) | The configured employee is sent, trimmed; an empty setting sends an empty element. | `SendOrderToOneCHandlerTests`, `SalesOneCWriteClientTests` |
| **SC-04** (R-04) | The same key and date replay; the same key with another date answers `idempotency_conflict`. | `WorkspaceCheckoutSplitPostgresTests` (Docker) |

## API, data and operation

- `createAdminWorkspaceOrder`: optional request field `deliveryDate`. `getAdminWorkspaceOrderById`: response field `deliveryDate` (null when none). Access, rate limit and `Idempotency-Key` do not change.
- Migration `AddOrderDeliveryDate`: `sales."Orders"."DeliveryDate" date null`; additive, the previous release keeps working. No index: nothing filters by it.
- Quality targets: no new query or call; the checkout and the 1C send keep their [targets](../../../architecture/overview/quality-targets.md).
- The [smoke command](../../../operations/jobs/host-jobs-cli.md#manual-1c-write-smoke-test) takes `--deliveryDate` and `--employeeId`.

## File-role map

```text
src/BuildingBlocks/BuildingBlocks.Integrations.OneC/Generated/Reference.cs          # RequestData: two new elements
src/Modules/Sales/
├── Sales.Domain/Orders/ValueObjects/DeliveryDate.cs                               # new: the day and its rule
├── Sales.Domain/Orders/Order.cs, Errors/OrderErrors.cs
├── Sales.Application/Abstractions/Workspace/Orders/WorkspaceOrderContracts.cs      # request and detail field
├── Sales.Application/Abstractions/Integrations/OneC/OneCOrderDeliveryRequest.cs
├── Sales.Application/Features/Orders/OneCDelivery/Send/OneCOrderEmployeeOptions.cs # new: the base employee
├── Sales.Application/Features/Orders/OneCDelivery/Send/SendOrderToOneCHandler.cs
├── Sales.Infrastructure/Orders/Admin/{Checkout/WorkspaceOrderCreator,Read/WorkspaceOrderReader}.cs
├── Sales.Infrastructure/Integrations/OneC/SalesOneCWriteClient.cs                  # wire format
└── Sales.Infrastructure/Migrations/20261228122037_AddOrderDeliveryDate.cs
```

## Audit (2026-12-28)

- **Checked, no finding:** the date is a value object with a factory returning a result, and only the `Order` root sets it; one `SaveChanges` transaction per checkout as before; a replay is answered before the date check, so a retry after midnight still returns the first result; no new query, index or cross-module reference; folder limits (`ArchitectureTests`).
- **AF-01, open, owner's decision:** the base employee's 1C code is not known yet, so `DefaultEmployeeId` is empty and 1C refuses orders by its specification. Do not release before the setting has a value.
- **AF-02, accepted:** the wire format follows the WSDL of 2026-12-28, where `DeliveryDate` is a required nillable string, not the optional `xs:date` of the specification v4.0. If 1C changes it, `RequestData` and the nil handling change with it. Not verified against a live 1C.
