# 017 — Warehouses, stock by warehouse and every price of a product

**Module:** Catalog (task runners in Host.Jobs, rights in Identity). **Status:** accepted 2026-12-28 (the owner asked for it and chose design A). **Date:** 2026-12-28.

1C got two new methods: the list of warehouses and the stock of each product by warehouse. Staff see in the admin what lies where, write their own description of a warehouse, see every price of a product and, while making an order, the warehouses that hold each product. The public site and the mobile app get none of it.

## Quality targets

[Quality targets](../../../architecture/overview/quality-targets.md) were read first: reads P95 1 s, writes P95 2 s, stock never older than the last run of its task. Expected volume: about 20 warehouses and a few rows for each product in stock. The stock read takes up to 200 products by primary key. The new sync reads the 1C roots one by one and saves each root once.

## Goal and boundaries

- **Given** a product 1C keeps in two warehouses, **when** a manager opens it or adds it to an order, **then** they see both warehouses with their quantities, and the total stays as before.
- **Out of scope:** the public site and the mobile app; choosing a warehouse in an order; changing stock; warehouses made by hand.

## Rules

- **WS-01. The list is 1C's.** The sync adds new warehouses and follows their names. An empty answer changes nothing.
- **WS-02. The description is ours.** Staff write up to 500 characters; no sync changes it.
- **WS-03. A gone warehouse** becomes inactive and leaves every read. Its row and description stay and return with it.
- **WS-04. Only where it is.** A row exists only for a positive quantity (two decimals). A warehouse or product we do not know is skipped and counted.
- **WS-05. Replace by root.** The answer for a 1C root replaces the rows of that root's products; other roots stay. The product's total stock is a different task's value and is not calculated from these rows, so the two can differ between runs.
- **WS-06. Reads.** `GET api/admin/warehouse-stocks` returns every asked product once, with its active warehouses, the largest quantity first.
- **WS-07. Tasks.** «Склади з 1С» (`warehouses`, Monday 06:30) and «Залишки по складах з 1С» (`warehouse-stocks`, daily 07:00 and 13:00) have a schedule and «Запустити зараз» like the others and start disabled ([platform/007](../../platform/007-background-tasks/README.md) R-12). The stock task refreshes the warehouse list first. «Повне оновлення з 1С» and `--job=full` run both and the employees ([sales/012](../../sales/012-one-c-employees/README.md)) after the catalogue.
- **WS-08. Every price.** A product's prices of all price types, each in its own currency; the site's retail type is marked.
- **WS-09. Purchase price.** The type `Catalog:Pricing:PurchasePriceTypeId` (default 7, «****5 ЗАКУП») is returned only to a caller with `extra.purchase-prices`. «Адміністратор» always has it; no other role gets it by default.

## API

| Operation | Method and path | Answer | Access |
| --- | --- | --- | --- |
| `getAdminWarehouses` | `GET api/admin/warehouses` | `{ syncedAt, items: [{ id, name, description, productCount }] }` | `catalog.warehouses` |
| `setAdminWarehouseDescription` | `PUT api/admin/warehouses/{warehouseId}/description`, body `{ description }` | 204; 400 too long; 404 unknown or inactive | `catalog.warehouses` |
| `getAdminProductWarehouseStocks` | `GET api/admin/warehouse-stocks?productIds=1&productIds=2` | `{ syncedAt, items: [{ productId, warehouses: [{ warehouseId, warehouseName, quantity }] }] }`; 400 none or over 200 | `catalog.products`, readers `sales.orders`, `catalog.warehouses` |
| `getAdminProductPrices` | `GET api/admin/products/{productId}/prices` | `[{ priceTypeId, priceTypeName, amount, currency, isSitePrice }]`; 404 | as the other product reads |

**Rate limit.** Cheap signed-in calls under the global soft limit. **Idempotency.** The description is a target value; a repeated sync leaves the same rows.

## Data

Schema `catalog`, additive migration `AddWarehouses`; the previous release ignores both tables. Rollback drops them and with them the descriptions.

- `Warehouses`: `Id` (1C code, PK), `Name`, `Description`, `IsActive`, `SyncedAt`, `StocksSyncedAt`.
- `WarehouseStocks`: `ProductId` + `WarehouseId` (PK, both FK with cascade), `Quantity` numeric(18,2); index on `WarehouseId`.

**Roles already in the database** do not get new rights by themselves: an administrator ticks «Склади» for «Менеджер» in «Ролі та доступ». The stock on product pages and in an order needs no new right.

## File-role map

| Role | File |
| --- | --- |
| Domain | `Catalog.Domain/Warehouses/` (`Warehouse` root, `WarehouseStock` record, ID, errors) |
| 1C | `IOneCClient`/`OneCClient` (`GetWarehousesAsync`, `GetProductStocksByWarehouseAsync`), DTOs in `Features/OneCSync/Source/Warehouses/` |
| Jobs | `Features/OneCSync/Jobs/Warehouses/`; runners `Host.Jobs/Tasks/Catalog/Warehouses/` |
| Use cases | `Features/Warehouses/`, `Features/Products/Queries/GetAdminProductPrices/` |
| Data | `Persistence/Warehouses/`, migration `AddWarehouses`; `CatalogDesignTimeDbContextFactory` builds migrations without a host |
| Endpoints | `Catalog.Api/Endpoints/Warehouses/`, `Endpoints/Products/GetAdminProductPrices/` |

## Scenarios

- **SC-01 (WS-01–WS-03).** New, renamed, gone, repeated and code-less warehouses; the description survives all of them.
- **SC-02 (WS-04, WS-05).** Changed, zero, repeated and unknown rows of one root; another root and the total stay; the same answer again changes nothing.
- **SC-03 (WS-06, WS-08, WS-09).** Reads per role; the largest quantity first; the purchase price only with its right.

## Evidence

- Unit: `tests/UnitTests/Catalog/Domain/WarehouseTests.cs`.
- Integration: `tests/IntegrationTests/Catalog/Warehouses/` (jobs and HTTP on an in-memory catalogue), `ScheduledTasksJobRunnerTests`, `SchedulerTickTests`.

## Final audit (2026-12-28, backend-code-audit, scope: this change and [sales/012](../../sales/012-one-c-employees/README.md))

[Quality targets](../../../architecture/overview/quality-targets.md) read first. The new reads are staff-only, by primary key or over some dozens of rows, so no hot path changes; their P95 is not measured before the release.

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-01 | Medium | The stock job added and removed `WarehouseStock` rows through the read context, without the root marker of the other own records. | Fixed: `WarehouseStock` is a root and is written through `ICatalogRepository`. |
| AF-02 | Low | A quantity with more decimals than the column would look changed on every run. | Fixed: it is rounded before the comparison; test `ARepeatedStockSync_ChangesNothing`. |
| AF-03 | Low | «Співробітники з 1С» can run while «Повне оновлення з 1С» reads the employees; two first inserts of one employee would meet at the primary key and fail one of the runs. | Accepted: the page shows the reason, no row is lost, and the next run repairs it. |
| AF-04 | Low | Each root is saved separately, so a failure of 1C between roots leaves some roots older. | Accepted, as for the other 1C tasks: the task is marked failed and a repeat is safe. |

Checked without findings: module boundaries and ownership, one use case per folder, validators in Ukrainian, folder axiom, additive migrations without foreign keys to other modules, no query in a loop, one save per root, permissions with a test per role, rate limit decision, OpenAPI rules, no secrets or 1C address in code, logs or documents. No new module, host or external system, so no ADR or C4 change.
