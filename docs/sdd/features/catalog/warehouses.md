# Warehouses and stock by warehouse

**Static code check:** 2026-12-28. **Module:** Catalog. **Consumer:** React Admin («Склади», products, a product, making an order). Never the public site.

The 1C warehouses with the description staff write, and how much of a product each one holds (spec [catalog/017](../../specs/catalog/017-warehouses-and-stock/README.md)).

## Structure and relationships

[SyncOneCWarehousesJob](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Jobs/Warehouses/SyncOneCWarehousesJob.cs) keeps the list in line with 1C and never touches a description; a warehouse 1C stops sending becomes inactive. [SyncOneCWarehouseStocksJob](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Jobs/Warehouses/SyncOneCWarehouseStocksJob.cs) replaces the rows of one 1C root in one save. The tasks «Склади з 1С» and «Залишки по складах з 1С» run them, and «Повне оновлення з 1С» runs both. The product's total stock comes from «Залишки з 1С» and is not a sum of these rows.

The group [WarehousesEndpoints](../../../../src/Modules/Catalog/Catalog.Api/Endpoints/Warehouses/WarehousesEndpoints.cs) serves the list and the description (`catalog.warehouses`) and the stock of up to 200 products (`catalog.products`, readers `sales.orders`, `catalog.warehouses`).

## Code structure

```text
src/
├── Bootstrapper/Host.Jobs/Tasks/Catalog/Warehouses/  # the two task runners
└── Modules/Catalog/
    ├── Catalog.Domain/Warehouses/                    # Warehouse (root), WarehouseStock
    ├── Catalog.Contracts/Warehouses/                 # answers of the API
    ├── Catalog.Application/Features/
    │   ├── Warehouses/                               # list, description, stock of products
    │   └── OneCSync/Jobs/Warehouses/                 # the two 1C jobs
    ├── Catalog.Infrastructure/Persistence/Warehouses/
    └── Catalog.Api/Endpoints/Warehouses/
```

## Structure diagram

```mermaid
flowchart LR
    T["Tasks «Склади», «Залишки по складах», «Повне оновлення»"] --> J["SyncOneCWarehousesJob, SyncOneCWarehouseStocksJob"]
    J --> C["IOneCClient → 1C"]
    J --> D["Warehouses, WarehouseStocks"]
    A["Admin"] --> E["Warehouses endpoints"] --> D
```

## Tests

[WarehouseTests](../../../../tests/UnitTests/Catalog/Domain/WarehouseTests.cs), [WarehouseSyncTests](../../../../tests/IntegrationTests/Catalog/Warehouses/WarehouseSyncTests.cs), [WarehousesApiTests](../../../../tests/IntegrationTests/Catalog/Warehouses/WarehousesApiTests.cs) (no Docker).

Focused run: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~Catalog.Warehouses"`.

## Related sources

[1C catalog import](one-c-import.md) · [Admin products](admin-products.md) · [Contract](../../contracts/openapi.json).
