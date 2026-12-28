# Host.Jobs CLI

`Host.Jobs` loads `appsettings.json` and environment variables. In Development it uses its **own** User Secrets, separate from `Host.Api`. From the repository root:

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet run --project src/Bootstrapper/Host.Jobs/Host.Jobs.csproj -- --job=<name>
```

| Job | Argument | Purpose |
| --- | --- | --- |
| `migrate` | — | Runs EF migrations for registered contexts in order, then seeders; changes schema and data |
| `migrate-slugs` | — | One-off: replaces legacy product and category slugs (`name-<id>`) with stable KMU 2010 slugs and keeps the old ones in history; a rerun changes nothing. See the [rollout](../../specs/catalog/005-stable-urls-and-category-content/design.md#rollout-and-rollback) |
| `full` | — | Full Catalog refresh for configured Doors, Hardware, and Cosmos root IDs, then the warehouses, the stock by warehouse and the 1C employees; the catalogue part ends with the attribute recognizer (as `recognize-catalog-attributes --apply`) and the list rebuild |
| `pricetypes` | — | Catalog price types |
| `category`, `productdetails`, `stocks`, `prices` | One or more `--rootId=<id>` | Targeted Catalog root refresh |
| `rebuild-projections` | — | Rebuild Catalog product-list read model |
| `media-cdn-sync` | `--dry-run` (optional) | Registers CDN pictures in the media library, then links them to products, refreshes the photo cache, and lays out product files in folders by category; with `--dry-run` only reports ([runbook](media-cdn-sync-runbook.md)) |
| `import-catalog-attributes` | `--dictionary=<path>`, `--csv=<path>` (default: `docs/catalog-attributes/…`), `--apply` | Loads the attribute dictionary and the recognizer CSV; without `--apply` only reports. Never changes manual or locked values or product names ([input files](../../../catalog-attributes/README.md)). Ends with the variant group build (groups, members, «Однакові варіанти»), which never moves products a person pinned. The jobs image contains both files; Cloud Run jobs `catalog-attributes-import-dry-run` (report) and `catalog-attributes-import-apply` (`--apply`) run only by hand |
| `recognize-catalog-attributes` | `--apply` | Recognizes attributes from current 1C names with the .NET recognizer and the embedded dictionary plus the owner's code decisions; without `--apply` only reports. Same rules as the import: manual and locked values and product names stay. Ends with the group build. Cloud Run jobs `catalog-attributes-recognize-dry-run` and `catalog-attributes-recognize-apply` run only by hand |
| `counterparties` | — | Sales counterparties |
| `counterparty-category-price-types` | — | Sales customer pricing rules |
| `sales-customers-full` | — | Counterparties first, then pricing rules |
| `tasks` | `--tasks=<key>:<runId>,...` | Tasks of «Фонові задачі» the scheduler tick claimed, one after another; only the tick starts it (Cloud Run job `kedr-tasks`), a run id unknown to the database is skipped ([runbook](background-tasks.md)) |

Example:

```powershell
dotnet run --project src/Bootstrapper/Host.Jobs/Host.Jobs.csproj -- --job=stocks --rootId=<one-c-root-id>
```

Repeat `--rootId` for multiple roots. Exit code `0` and `[SUCCESS] Job finished OK` mean no exception occurred; separately check the number of imported records. Exit code `1` means a job, argument, or execution error; code `2` means a required `--rootId` is missing. For `migrate`, verify the result using the [migration guide](../data/migrations-and-seeding.md).

Orders to 1C are not a Host.Jobs command: they go through the Sales outbox ([Sales/1C runbook](sales-one-c-runbook.md#manager-order-delivery)).

## Manual 1C write smoke test

This command performs a real `CreateSiteRequest` write. Use only a test 1C endpoint and test counterparty/product data. Provide `OneCSoap:Endpoint`, `Username`, and `Password` through `Host.Jobs` User Secrets or environment variables; do not put them in `appsettings.json` or command arguments.

```powershell
$env:DOTNET_ENVIRONMENT = 'Development'
dotnet run --project src/Bootstrapper/Host.Jobs/Host.Jobs.csproj -- --job=one-c-smoke-write --counterpartyId=000000298 --productId=8190 --quantity=10 --amount=1000 --orderNumber=TEST-SO-20260818-001 --comment='TEST: manual SOAP verification.' --employeeId=Магазин --deliveryDate=2026-12-30
```

1C refuses an order without an employee, so pass `--employeeId`; `--deliveryDate` is optional. Numeric product IDs are left-padded with zeroes to nine characters: `8190` is sent as `000008190`. A confirmed 1C document ID yields exit code `0`; a business rejection yields code `3`.

The feature specification's [1C write smoke test](../../specs/sales/001-admin-order-one-c-sync/tasks/test/06.3-one-c-write-smoke-test.md) keeps the recorded live-test evidence, response interpretation, and code map.
