# Price types and their currency

**Static code check:** 2026-11-30. **Module:** Catalog.

The 1C price types («*ОПТ $», «Розница халтмаг 30%» and the others) with the currency staff set for each, `UAH` or `USD`. 1C sends a price per product and price type but no currency, so the currency lives on our price type and every price takes it ([ADR-0018](../../architecture/decisions/0018-price-type-owns-its-currency.md), spec [sales/010](../../specs/sales/010-price-type-currency-split-orders/README.md)).

## Structure and relationships

[PriceType](../../../../src/Modules/Catalog/Catalog.Domain/PriceTypes/PriceType.cs) holds `Currency` (the shared-kernel [CurrencyCode](../../../../src/BuildingBlocks/BuildingBlocks.Domain/Monetary/CurrencyCode.cs)). A type new from 1C gets USD when its name holds `$`, otherwise UAH; the [price type job](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Jobs/SyncOneCPriceTypesJob.cs) changes only the name afterwards. The [price job](../../../../src/Modules/Catalog/Catalog.Application/Features/OneCSync/Jobs/SyncOneCPricesJob.cs) stamps each [ProductPrice](../../../../src/Modules/Catalog/Catalog.Domain/Products/Prices/ProductPrice.cs) with its type's currency.

Admin «Типи цін» reads the list through [GetPriceTypesHandler](../../../../src/Modules/Catalog/Catalog.Application/Features/PriceTypes/Queries/GetPriceTypes/GetPriceTypesHandler.cs) and changes a currency through [SetPriceTypeCurrencyHandler](../../../../src/Modules/Catalog/Catalog.Application/Features/PriceTypes/Commands/SetPriceTypeCurrency/SetPriceTypeCurrencyHandler.cs): one transaction saves the type and re-stamps all its prices with a set-based update (`ExecuteUpdate`), nothing is converted. The site's retail type (`Catalog:Pricing:RetailPriceTypeId`, 11) stays UAH: `PriceType.ChangeCurrency` answers 409 `Catalog.PriceType.RetailMustBeUah`. The same currency again changes nothing (a target value, safe to repeat).

Other readers: Sales takes the price with its currency from `ICatalogSalesReader.GetPricesAsync` and the type currencies from `GetPriceTypeCurrenciesAsync` and `ICatalogReferenceDataReader.GetPriceTypesAsync`; the site order check uses `GetRetailPriceCurrencyAsync`; the mobile snapshot sends only UAH prices; the [retail price file](retail-price-file.md) works only for a UAH retail type.

| Operation | Method and path | Answer |
| --- | --- | --- |
| `getAdminPriceTypes` | `GET /api/admin/price-types` | `[{ id, name, currency }]` by id |
| `setAdminPriceTypeCurrency` | `PUT /api/admin/price-types/{priceTypeId}/currency`, body `{ currency }` | `{ id, name, currency }`; 400 not `UAH`/`USD`, 404 unknown type, 409 retail type |

Both use the permission `catalog.price-types` and the global soft rate limit (cheap signed-in calls).

## Code structure

```text
src/
├── BuildingBlocks/BuildingBlocks.Domain/Monetary/      # CurrencyCode, Money, MoneyTotals, MoneyErrors
└── Modules/Catalog/
    ├── Catalog.Domain/PriceTypes/                      # PriceType.Currency, ChangeCurrency, PriceTypeErrors
    ├── Catalog.Contracts/Pricing/AdminPriceTypeDto.cs  # id, name, currency
    ├── Catalog.Application/Features/PriceTypes/
    │   ├── Queries/GetPriceTypes/                      # query, handler
    │   └── Commands/SetPriceTypeCurrency/              # command, validator, handler (one transaction, re-stamp)
    ├── Catalog.Api/Endpoints/
    │   └── PriceTypes/                                 # GetAdminPriceTypes, SetAdminPriceTypeCurrency
    └── Catalog.Infrastructure/Persistence/
        ├── PriceTypes/PriceTypeConfiguration.cs        # Currency char(3)
        └── Migrations/20261130171526_PriceTypeCurrency.cs  # column, USD for 1,3,4,6,7,8,12,14, re-stamp prices
```

## Structure diagram

```mermaid
flowchart LR
    A["Admin «Типи цін»"] --> B["PUT /api/admin/price-types/{id}/currency"]
    B --> C["SetPriceTypeCurrencyHandler"]
    C --> D["PriceType.ChangeCurrency"]
    C --> E["ProductPrices: ExecuteUpdate currency"]
    F["SyncOneCPriceTypesJob"] --> G["name only; new type: $ → USD"]
    H["SyncOneCPricesJob"] --> E
    E --> I["Sales: workspace prices per currency"]
```

## Tests

[PriceTypeCurrencyTests](../../../../tests/UnitTests/Catalog/PriceTypes/PriceTypeCurrencyTests.cs), [SetPriceTypeCurrencyValidatorTests](../../../../tests/UnitTests/Catalog/PriceTypes/SetPriceTypeCurrencyValidatorTests.cs), [MoneyTests](../../../../tests/UnitTests/BuildingBlocks/Monetary/MoneyTests.cs), [PriceTypesApiTests](../../../../tests/IntegrationTests/Catalog/PriceTypes/PriceTypesApiTests.cs) and the currency stamp in [PriceImportTests](../../../../tests/IntegrationTests/Catalog/Import/PriceImportTests.cs) (without Docker), and [PriceTypeCurrencyPostgresTests](../../../../tests/IntegrationTests/Catalog/PriceTypes/PriceTypeCurrencyPostgresTests.cs) (the re-stamp on PostgreSQL; needs Docker, runs in CI).

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~PriceType|FullyQualifiedName~Monetary"` and `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Catalog.PriceTypes"`.

## Related sources

[SDD sales/010](../../specs/sales/010-price-type-currency-split-orders/README.md) · [ADR-0018](../../architecture/decisions/0018-price-type-owns-its-currency.md) · [1C catalog import](one-c-import.md) · [Admin order workspace](../sales/admin-order-workspace.md).
