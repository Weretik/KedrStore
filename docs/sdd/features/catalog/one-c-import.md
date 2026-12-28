# 1C catalog import

**Static code check:** 2026-12-28. **Module:** Catalog.

Background import of categories, product details, prices, price types, stock, and [warehouses with their stock](warehouses.md).

## Structure and relationships

[Host.Jobs](../../../../src/Bootstrapper/Host.Jobs/Program.cs) runs the [full job](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Jobs/SyncOneCFullJob.cs) and individual jobs; «Повне оновлення з 1С» and `--job=full` add the warehouses, the stock by warehouse and the [employees](../sales/one-c-employees.md) after it. The [client contract](../../../../src/Modules/Catalog/Catalog.Application/Abstractions/Integrations/IOneCClient.cs) isolates 1C; [OneCClient](../../../../src/Modules/Catalog/Catalog.Infrastructure/Integrations/OneC/OneCClient.cs) implements access; [CatalogEfRepository](../../../../src/Modules/Catalog/Catalog.Infrastructure/Persistence/CatalogEfRepository.cs) persists data.

The [category job](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Jobs/SyncOneCCategoryJob.cs) and [product details job](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Jobs/SyncOneCProductDetailsJob.cs) load every row of the root once (deleted ones included), compare in memory, and save once:

- a row changes only when a 1C field changed; a product's 1C fields are its name, category, pack quantity, site/new/sale flags, and «Производитель» (`Manufacturer`, trimmed and cut to 100 characters, the brand of the Google Merchant feed, [spec 013](../../specs/catalog/013-merchant-feed/README.md));
- a row missing from a non-empty 1C response is soft-deleted, unless that would delete more than 30% of the root's active rows ([MassDeletionGuard](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Sync/MassDeletionGuard.cs));
- a returning row is restored with its old slug;
- a slug is created once, for new rows only, through [SlugService](../../../../src/Modules/Catalog/Catalog.Application/Features/Slugs/Shared/SlugService.cs), and is never rewritten by the import.

The price type job updates only a type's name; a new type gets USD when its name holds `$`, otherwise UAH, and staff change it later in [price types](price-types.md). A price takes the currency of its price type (1C sends none); a price of a type not yet synced is skipped with a warning (spec [sales/010](../../specs/sales/010-price-type-currency-split-orders/README.md)).

The price job leaves alone the prices the owner's Excel file locked (`ProductPrice.LockedFromOneCAt`, [retail prices from a file](retail-price-file.md)): it neither changes nor removes them and logs how many it kept.

Products find their category by name through [CategoryNameMap](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Sync/Categories/CategoryNameMap.cs): a missing or ambiguous name keeps the current category (or skips a new product) and is reported in one warning. Each phase logs its duration and counters through [ImportCounters](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Sync/ImportCounters.cs). The projection rebuild leaves out products of deleted categories.

## Code structure

The tree lists verified entry points and key components, not every supporting file.

```text
src/
├── Bootstrapper/Host.Jobs/Program.cs  # runs the job (incl. migrate-slugs)
└── Catalog/
    ├── Catalog.Application/
    │   ├── Integrations/OneC/
    │   │   ├── Contracts/IOneCClient.cs  # port and contract
    │   │   ├── Jobs/  # full, category, product details, stocks, prices, price types
    │   │   └── Sync/  # counters, deletion guard, name map, manual hierarchy, translations
    │   └── Jobs/Slugs/MigrateLegacySlugsJob.cs  # one-off move to stable slugs
    └── Catalog.Infrastructure/
        ├── Integrations/OneC/Client/OneCClient.cs  # infrastructure implementation
        ├── Projections/ProductListProjectionRebuilder.cs  # list projection
        └── Repositories/CatalogEfRepository.cs  # data access
```

## Structure diagram

```mermaid
flowchart LR
    A["Host.Jobs"] --> B["SyncOneCFullJob and individual jobs"]
    B --> C["IOneCClient"]
    C --> D["OneCClient"]
    D --> E["1C"]
    B --> S["Sync helpers + SlugService"]
    B --> F["CatalogEfRepository"]
    F --> G["Catalog data"]
```

## Tests

[CosmosProductMappingTests.cs](../../../../tests/UnitTests/Catalog/Application/CosmosProductMappingTests.cs) · [ImportSyncTests.cs](../../../../tests/UnitTests/Catalog/Sync/ImportSyncTests.cs) · [ProductImportSoftDeleteTests.cs](../../../../tests/IntegrationTests/Catalog/Import/ProductImportSoftDeleteTests.cs) · [CategoryImportSoftDeleteTests.cs](../../../../tests/IntegrationTests/Catalog/Import/CategoryImportSoftDeleteTests.cs)

The 1C client itself has no automated tests; the import tests use a fake client and an in-memory database.

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Catalog"` and `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Catalog.Import"`.

## Related sources

[CLI](../../operations/jobs/host-jobs-cli.md) · [Import flow](../../architecture/integrations/one-c/catalog-import-flow.md) · [Root SDD](../../specs/catalog/cosmos-one-c-root/README.md) · [Stable URLs SDD](../../specs/catalog/005-stable-urls-and-category-content/README.md).
