# Customers and counterparties

**Static code check:** 2026-10-22. **Module:** Sales.

Admin counterparty list and details, local synchronization with the full 1C list, and deferred deletion of linked Identity users.

`GET /api/admin/customers` applies `searchTerm` to ID, name, and phone, and applies separate `counterpartyId`, `name`, and `phone` filters to the complete active set. Conditions are combined with AND; `totalRecords` is calculated before paging; `sort` orders by `name`/`counterpartyId`/`phone` in either direction with stable ID as a tie-breaker. Details and synchronization remain separate use cases.

Details retain price type and category IDs and add their Catalog lookup names and currencies (`defaultPriceTypeCurrency`, `priceTypeCurrency`, spec [sales/010](../../specs/sales/010-price-type-currency-split-orders/README.md)) through batched `ICatalogReferenceDataReader.GetPriceTypesAsync`. If a lookup record is missing, its name and currency fields are `null`; the rule is retained.

Under the confirmed 1C contract, `GetCounterpartiesAsync` returns the complete list in one array. `SyncOneCCounterpartiesJob` builds the set of source IDs before validation and Identity provisioning; a present but skipped row is not treated as stale. An empty array or any row without an ID stops deletion for that pass.

`ICounterpartySyncStore.RemoveStaleAsync` (implemented by `CounterpartySyncStore`) transactionally deletes local Order/Draft dependencies and adds a `CounterpartyRemoved` message to the shared Sales outbox in the same transaction ([platform spec 006](../../specs/platform/006-transactional-outbox/README.md), R-014). The outbox tick runs `RemovedCounterpartyIdentityDeleter`, which deletes the Identity user through `Identity.Contracts` and retries on the outbox schedule; it does not delete a user linked to a current Counterparty. [CounterpartyReconciliationPostgresTests](../../../../tests/IntegrationTests/Sales/Persistence/Customers/CounterpartyReconciliationPostgresTests.cs) covers the removal, the message, and the kept user.

## Structure and relationships

The Minimal API group [CustomersEndpoints](../../../../src/Modules/Sales/Sales.Api/Endpoints/Customers/CustomersEndpoints.cs) (tag `AdminCustomers`, permission `sales.customers`) reads through the [list handler](../../../../src/Modules/Sales/Sales.Application/Features/Customers/Queries/GetCustomerList/GetCustomerListHandler.cs) and [details handler](../../../../src/Modules/Sales/Sales.Application/Features/Customers/Queries/GetCustomerById/GetCustomerByIdHandler.cs). [Counterparty](../../../../src/Modules/Sales/Sales.Domain/Customers/Counterparty.cs) is the domain model; the [sync job](../../../../src/Modules/Sales/Sales.Application/Features/OneCSync/Jobs/SyncOneCCounterpartiesJob.cs) updates it from 1C through the [`ICounterpartySyncStore`](../../../../src/Modules/Sales/Sales.Application/Abstractions/Customers/ICounterpartySyncStore.cs) port, and its [store](../../../../src/Modules/Sales/Sales.Infrastructure/Persistence/Customers/CounterpartySyncStore.cs) atomically clears Sales dependencies and queues Identity deletion in the outbox.

## Code structure

The tree lists verified entry points and key components; it does not include every supporting file.

```text
src/
├── Modules/Sales/
│   ├── Sales.Api/Endpoints/Customers/                       # HTTP group, one endpoint per use case, query parameters
│   ├── Sales.Application/Features/Customers/Queries/
│   │   ├── GetCustomerById/GetCustomerByIdHandler.cs  # use-case handler
│   │   └── GetCustomerList/GetCustomerListHandler.cs  # use-case handler
│   ├── Sales.Application/Abstractions/Customers/ICounterpartySyncStore.cs  # port the 1C sync loads and saves through
│   ├── Sales.Application/Features/OneCSync/
│   │   ├── Jobs/SyncOneCSalesCustomersFullJob.cs  # «Клієнти з 1С»: counterparties, then category price types
│   │   ├── Jobs/SyncOneCCounterpartiesJob.cs  # source ID set and upsert
│   │   ├── Jobs/SyncOneCCounterpartyCategoryPriceTypesJob.cs  # category price types
│   │   └── Counterparties/  # results and CounterpartyContactNormalizer
│   ├── Sales.Domain/Customers/Entities/Counterparty.cs  # domain model
│   └── Sales.Infrastructure/
│       ├── Customers/CustomerReadService.cs  # search, filters, ordering, count, and paging
│       ├── Integrations/OneC/SalesOneCReadClient.cs  # full 1C array → Sales DTO
│       ├── Persistence/Customers/CounterpartySyncStore.cs  # the sync port; transactional stale deletion + CounterpartyRemoved message
│       └── Customers/RemovedCounterpartyIdentityDeleter.cs  # outbox handler: deletes the Identity user
└── Modules/Identity/
    └── Identity.Infrastructure/Users/ImportedCounterpartyIdentityProvisioningService.cs  # Identity lifecycle
```

## Structure diagram

```mermaid
flowchart LR
    A["GetCustomerListEndpoint"] --> B["GetCustomerListHandler"]
    A --> C["GetCustomerByIdHandler"]
    B --> G["CustomerReadService"]
    G --> D["Counterparty"]
    C --> D
    E["1C full snapshot"] --> F["SalesOneCReadClient"]
    F --> I["SyncOneCCounterpartiesJob"]
    I --> D
    I --> J["CounterpartySyncStore (ICounterpartySyncStore)"]
    J --> K["Sales transaction: Orders, Drafts, Counterparty + outbox message"]
    K --> L["Outbox tick: RemovedCounterpartyIdentityDeleter"]
    L --> M["Identity provisioning service"]
    G --> H["CatalogReferenceDataReader"]
```

## Tests

[GetCustomerListQueryHandlerTests.cs](../../../../tests/UnitTests/Sales/Application/Customers/GetCustomerListQueryHandlerTests.cs) · [GetCustomerByIdQueryHandlerTests.cs](../../../../tests/UnitTests/Sales/Application/Customers/GetCustomerByIdQueryHandlerTests.cs) · [AdminCustomerApiTests.cs](../../../../tests/IntegrationTests/Sales/Api/AdminCustomerApiTests.cs) · [CounterpartyReconciliationPostgresTests.cs](../../../../tests/IntegrationTests/Sales/Persistence/Customers/CounterpartyReconciliationPostgresTests.cs) · [SalesCustomerReadModelTests.cs](../../../../tests/IntegrationTests/Sales/Persistence/Customers/SalesCustomerReadModelTests.cs) · [SalesCustomerReferenceNamesTests.cs](../../../../tests/IntegrationTests/Sales/Persistence/Customers/SalesCustomerReferenceNamesTests.cs)

Focused run: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~Customer|FullyQualifiedName~Counterparty"` and `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~Customer|FullyQualifiedName~Counterparty"`.

## Related sources

[Contract](../../contracts/openapi.json) · [Customer read SDD](../../specs/sales/003-customer-read-api/README.md) · [1C reconciliation SDD](../../specs/sales/007-customer-sync-reconciliation/README.md) · [Runbook](../../operations/jobs/sales-one-c-runbook.md).
