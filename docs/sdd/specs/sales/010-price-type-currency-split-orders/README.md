# 010 — Price type currency and a checkout split by currency

- **Modules:** Catalog (price types and prices), Sales (workspace, orders, site orders), BuildingBlocks (money)
- **Consumer:** React Admin (kedr-web, same branch `feat/price-type-currency-split-orders`); the mobile app and the site do not change
- **Status:** accepted by the owner 2026-11-30 (agreed brief); implemented 2026-11-30
- **Decision record:** [ADR-0018](../../../architecture/decisions/0018-price-type-owns-its-currency.md)

## Goal and scope

Since 2026-11-30 eight 1C price types hold dollar prices (1 «*ОПТ $», 3 «*1 КРУПН ОПТ», 4 «МЕЛКИЙ ОПТ $», 6 «**2 СУПЕР ОПТ», 7 «****5 ЗАКУП», 8 «****4 Кр Дв», 12 «РОЗНИЦА $», 14 «К-$»); 2, 5, 9, 10, 11, 13 and 15 stay in hryvnias. 1C sends no currency, and it takes an order's currency from the first line's price type.

Given a customer whose price types give UAH and USD lines, when a manager checks out the cart, then the workspace shows each price and total in its own currency, and 1C gets two orders, one in hryvnias and one in dollars, each naming the other.

**Out of scope:** currency conversion and rates; customer debt and balance; a currency in the 1C protocol; the mobile app and the site (they keep hryvnias); deciding the future of `POST /api/admin/orders` (stays, UAH).

## Quality targets

No new hot path. The quote, checkout and reads keep their targets in [quality targets](../../../architecture/overview/quality-targets.md) (system default): the quote reads one more small table (price type currencies, about fifteen rows) in its existing batch; the checkout writes one more order at most. The currency change is a rare admin action that updates the prices of one type (up to a few thousand rows) in one set-based statement. Targets read at the audit: reads P95 ≤ 1 s (current 328 ms) and writes P95 ≤ 2 s (current 1 159 ms), both met; the open gaps of that file (alerts, availability figure) are not this feature's.

**Architecture questions.** No new library, database, external service or paid resource (NodaMoney removed). Money: prices and order amounts only, no stock or limits; amounts come from the server's quote, never from the request. Access: permission policies (`CanManageProducts`, `CanManageOrders`), Customer gets 403 (`PriceTypesApiTests`); price types belong to no user, so no owner check. Personal data: none new. Log: the currency change logs the type, currency and re-stamped price count. Action journal: ➖ the project has no staff action journal; the log line is the record.

## Rules

Rule numbers follow the agreed brief's decisions, as the code comments cite them.

- **R-01.** The currency (`UAH` or `USD`) is a column of `catalog."PriceType"`, set by staff. The 1C price type sync updates only the name. A type new from 1C gets USD when its name contains `$`, otherwise UAH. The migration sets USD for types 1, 3, 4, 6, 7, 8, 12, 14 and stamps every `ProductPrices.CurrencyIso` from its type.
- **R-02.** A price synced from 1C takes the currency of its price type (a price of a type not yet synced is skipped with a warning). `PUT /api/admin/price-types/{priceTypeId}/currency` changes a type's currency and re-stamps all its prices in the same transaction; nothing is converted; the same currency again changes nothing. The site's retail type (`Catalog:Pricing:RetailPriceTypeId`, 11) stays UAH: another currency answers 409 `Catalog.PriceType.RetailMustBeUah`. The Excel retail price import answers 409 `Catalog.PriceType.FileNeedsUah` while the retail type is not UAH.
- **R-03.** Money is the shared-kernel `Money` (`BuildingBlocks.Domain/Monetary/`): `Create` and `Add` return `DomainResult`; adding two currencies is an error, never a number; arithmetic is checked (overflow is an error). `MoneyTotals` keeps one sum per currency, UAH first. Catalog no longer uses NodaMoney.
- **R-04.** One checkout (one request, one `Idempotency-Key`) creates one order per currency, UAH first, in one transaction, each with its own `OrderPlaced` outbox message to 1C. Orders get `Currency` and `CheckoutId` (Guid v7; null for older orders, site orders and the old create). The idempotency record keeps the `CheckoutId`; a replay returns every order of the checkout; the same key with other data answers 409 `idempotency_conflict`. The quote fingerprint includes each line's currency.
- **R-05.** Every checkout order's 1C comment ends with «Гривнева заявка» or «Доларова заявка» after the manager's comment (« · » between); a split checkout adds « · пара: <номер парної заявки>». The manager's comment is limited to 936 characters (1000 − 64 reserved), so the marks always fit.
- **R-06.** A discount or markup is entered per unit in the line's currency; the unit price after a discount is at least 1 unit of that currency (1 ₴ or 1 $). Messages name ₴ or $.
- **R-07.** A draft stays one document with mixed lines; its details return each line's `currency` and `totals` per currency.
- **R-08.** No conversion anywhere; customer debt and balance are untouched. The quote returns `currency` per line and `totals: [{ currency, amount, adjustmentAmount }]` (one per currency present, UAH first); customer prices carry `currency`.
- **R-09.** Site quick orders stay one UAH order; when the retail type is not UAH, making the 1C order fails the attempt (the outbox retries) instead of sending dollar prices as hryvnias.
- **R-10.** The old `POST /api/admin/orders` stays and makes UAH orders.
- **R-11.** Order list and detail (`getAdminOrders`, `getAdminOrderById`, workspace order reads, overview `latestOrders`) return `currency` and `checkoutId`; the detail also returns `linkedOrders: [{ orderId, orderNumber, currency }]`, the other orders of its checkout. `getAdminCustomerById` returns the currency of the default and per-category price types.
- **R-12.** The old mobile app keeps working: its catalog snapshot keeps its shape and sends only UAH prices, and the legacy `totalAmount` of a quote or draft covers UAH lines only.
- **R-13.** (Added 30.11 for the checkout product list.) Customer prices, quote lines and draft lines also return `priceTypeId`, `priceTypeName` and `priceTypeRuleCategoryId`: the customer's price type that priced the product and the category of the customer rule that chose it (`null` = the default type). A customer price returns the type even when the product has no price in it, so the Admin can say «немає ціни в …». The fields are only added; old clients ignore them.

## Scenarios

| ID | Scenario | Evidence |
| --- | --- | --- |
| **SC-01** (R-01) | A new 1C type «ОПТ $» gets USD, «Роздріб» gets UAH; a sync that renames a USD type keeps USD. | `PriceTypeCurrencyTests`, `PriceTypeCurrencyPostgresTests` (Docker) |
| **SC-02** (R-02) | Type 4 is set to UAH and back to USD: the answer is `{ id, name, currency }`, every price of type 4 has the new currency, other types keep theirs; a second identical call changes nothing. | `PriceTypesApiTests`, `PriceTypeCurrencyPostgresTests` (Docker) |
| **SC-03** (R-02) | Type 11 set to USD → 409 with the Ukrainian message; `EUR` → 400; unknown id → 404; Customer → 403. | `PriceTypesApiTests`, `SetPriceTypeCurrencyValidatorTests` |
| **SC-04** (R-02) | The retail file upload while type 11 is USD → 409, no price changes. | `RetailPricesApiTests` |
| **SC-05** (R-03, R-06) | Money adds within a currency, refuses two currencies and an overflow; a 10 $ price with a −9.50 $ discount → 400 «1.00 $», −9 $ passes. | `MoneyTests`, `MoneyTotalsTests`, `OrderLinePricingTests` |
| **SC-06** (R-08, R-12) | A customer with a USD default type and a UAH category rule: the quote returns each line's currency and two totals, UAH first; `totalAmount` = the UAH total. | `WorkspacePricingTests` |
| **SC-07** (R-04, R-05) | Checkout of that quote: two orders, UAH then USD, one `CheckoutId`, two outbox messages; comments «… · Гривнева заявка · пара: SO-…» and «… · Доларова заявка · пара: SO-…»; a replay returns both; other data with the key → 409; two parallel requests with one key make one checkout. A one-currency checkout makes one order without «пара». | `OrderCheckoutTests`, `WorkspaceCheckoutSplitPostgresTests` (Docker) |
| **SC-08** (R-11) | Order list and detail show `currency` and `checkoutId`; the detail of the UAH order links the USD one. | `ManagerOrderReadApiTests`, `GetOrderByIdQueryHandlerTests`, `WorkspaceCheckoutSplitPostgresTests` (Docker) |
| **SC-10** (R-13) | A product two levels under the rule's category gets the rule's type and `priceTypeRuleCategoryId` = the rule's category; a product elsewhere gets the default type and `null`; a product without a price still gets its type; an unknown product gets `null`s. | `WorkspacePricingTests` |
| **SC-09** (R-09) | A site order while type 11 is USD fails the 1C attempt and adds nothing; otherwise the order is UAH without a checkout. | `CreateOneCOrderFromQuickOrderTests` |

## API

OpenAPI is generated from the code: [openapi.json](../../../contracts/openapi.json). Currency is the string `UAH` or `USD`.

| Operation | Change |
| --- | --- |
| `getAdminPriceTypes` — `GET /api/admin/price-types` | New: `[{ id, name, currency }]` by id. |
| `setAdminPriceTypeCurrency` — `PUT /api/admin/price-types/{priceTypeId}/currency`, body `{ currency }` | New: `{ id, name, currency }`; 400 invalid currency, 404 unknown type, 409 retail type. |
| `getAdminWorkspaceCustomerPrices` | `currency` on each price (the type's currency even when the product has no price). |
| `quoteAdminWorkspaceOrder` | `currency` on each line; `totals`; `totalAmount` legacy (UAH). |
| `createAdminWorkspaceOrder` | Keeps `orderId`, `orderNumber`, `totalAmount`, `syncStatus` (first order); adds `checkoutId` (null when replaying an order made before this change) and `orders: [{ orderId, orderNumber, currency, totalAmount, syncStatus }]`. |
| Draft details | `currency` on each line, `totals`; `totalAmount` legacy (UAH). |
| `getAdminOrders`, `getAdminOrderById`, workspace order list and detail, overview `latestOrders` | `currency`, `checkoutId`; detail `linkedOrders`. |
| `getAdminCustomerById` | `defaultPriceTypeCurrency`, `priceTypeCurrency` on each category rule (null when the type is unknown). |

**Access.** Both new endpoints use `CanManageProducts` (Manager, Seo, Admin), like the other admin catalog reads and the retail price file. **Rate limit.** Both are cheap signed-in staff calls: the global soft limit is enough ([rate limit rules](../../../standards/rate-limit-rules.md)); no named policy. **Idempotency.** The currency change sets a target value (repeat = same state, no key). The checkout keeps its `Idempotency-Key`; the record now covers every order of the checkout ([idempotency rules](../../../standards/idempotency-rules.md)). The site order handler keeps its state check (`OneCOrderId`).

## Data

- Catalog migration `20261130171526_PriceTypeCurrency`: `PriceType.Currency char(3) not null default 'UAH'`; SQL sets USD for ids 1, 3, 4, 6, 7, 8, 12, 14 and stamps `ProductPrices.CurrencyIso` from the type. Down: prices back to UAH, column dropped.
- Sales migration `20261130171537_OrderCurrencyAndCheckout`: `Orders.Currency char(3) not null default 'UAH'`, `Orders.CheckoutId uuid null` with the filtered index `IX_Orders_CheckoutId` (`CheckoutId IS NOT NULL`, for linked orders and replays), `OrderIdempotencyRecords.CheckoutId uuid null`.
- Both are additive with a default, so the previous release keeps reading and inserting (expand only). Database map: [catalog products](../../../architecture/data-model/catalog-products.md), [sales orders](../../../architecture/data-model/sales-orders.md).

**Commits per use case.** The currency change: one transaction (save of the type plus one `ExecuteUpdate` of its prices). The checkout: one transaction for all orders, their outbox messages and the idempotency record (`OrderCreationStore.PersistAsync`); a stop half-way leaves nothing. **Concurrency.** A currency change racing the 1C price sync: the sync stamps from the type it read, so a price written in the same second may carry the old currency until the next sync (hourly); accepted, rare admin action. Two checkouts with the same key: the unique index on the record, the loser replays.

## Design

- BuildingBlocks: `Monetary/CurrencyCode`, `Money`, `MoneyTotals`, `MoneyErrors`.
- Catalog Domain: `PriceType.Currency`, `Create` (guess from `$`), `UpdateName`, `ChangeCurrency(currency, isSiteRetailType)` → `DomainResult<bool>`; `PriceTypeErrors`; `ProductPrice` uses `Money`.
- Catalog Application: `Features/PriceTypes/Queries/GetPriceTypes`, `Commands/SetPriceTypeCurrency` (validator: `UAH` or `USD`, Ukrainian message); `SyncOneCPricesJob` stamps from the type; `ImportRetailPricesHandler` checks UAH. Contracts: `AdminPriceTypeDto`; `ICatalogSalesReader.GetPricesAsync` returns every currency with `Currency`, plus `GetPriceTypeCurrenciesAsync` and `GetRetailPriceCurrencyAsync`; `ICatalogReferenceDataReader.GetPriceTypesAsync` replaces `GetPriceTypeNamesAsync` (Sales is the only consumer, changed in the same PR).
- Sales Domain: `Order.Currency`, `CheckoutId`, `CreateFromCheckout`, `LinkCheckoutPair`; `OrderCheckoutComment`; `OrderLinePricing` in `Money`.
- Sales Infrastructure: `CustomerPriceResolver` (price and currency), `AdminWorkspacePricing` (totals, fingerprint with currency), `WorkspaceOrderCreator` (group by currency, replay by checkout), `OrderCreationStore` (several orders, pair link), readers with `currency`, `checkoutId`, `CheckoutLinkedOrders`; `SitePriceCurrency` adapter for the quick order guard.

## File-role map

```text
src/BuildingBlocks/BuildingBlocks.Domain/Monetary/        # CurrencyCode, Money, MoneyTotals, MoneyErrors (new)
src/Modules/Catalog/
├── Catalog.Domain/PriceTypes/PriceType.cs, PriceTypeErrors.cs           # currency, guess, change, retail rule
├── Catalog.Domain/Products/Prices/ProductPrice.cs                      # Money instead of NodaMoney
├── Catalog.Contracts/Pricing/AdminPriceTypeDto.cs                      # new
├── Catalog.Contracts/Sales/ICatalogSalesReader.cs                      # prices with currency, type currencies
├── Catalog.Contracts/Reference/ICatalogReferenceDataReader.cs          # GetPriceTypesAsync
├── Catalog.Application/Features/PriceTypes/{Queries/GetPriceTypes, Commands/SetPriceTypeCurrency}/   # new
├── Catalog.Application/Features/OneCSync/Jobs/SyncOneCPricesJob.cs     # stamp from the type
├── Catalog.Application/Features/RetailPrices/…/ImportRetailPricesHandler.cs, Shared/RetailPriceStatusReader.cs  # UAH guard
├── Catalog.Infrastructure/Contracts/{Sales/CatalogSalesReader.cs, Reference/CatalogReferenceDataReader.cs}
├── Catalog.Infrastructure/Persistence/PriceTypes/PriceTypeConfiguration.cs, Migrations/20261130171526_PriceTypeCurrency.cs
└── Catalog.Api/Endpoints/PriceTypes/                                   # new: list and currency change
src/Modules/Sales/
├── Sales.Domain/Orders/Order.cs, OrderCheckoutComment.cs, Pricing/OrderLinePricing.cs, Errors/
├── Sales.Application/Abstractions/Workspace/{Pricing,Orders,Drafts}/   # currency, totals, checkout orders
├── Sales.Application/Abstractions/Catalog/ISitePriceCurrency.cs         # new
├── Sales.Application/Features/QuickOrders/ToOneC/CreateOneCOrderFromQuickOrderHandler.cs   # UAH guard
├── Sales.Application/Features/{Orders,Customers}/Queries/…Dto.cs       # currency fields
├── Sales.Infrastructure/Orders/Admin/{Pricing,Checkout,Read,Drafts}/   # resolver, quote, creator, readers, CheckoutLinkedOrders
├── Sales.Infrastructure/Orders/OrderCreationStore.cs, OrderReadService.cs
├── Sales.Infrastructure/Adapters/Catalog/SitePriceCurrency.cs          # new
├── Sales.Infrastructure/Persistence/Orders/                            # Currency, CheckoutId, index; record CheckoutId
├── Sales.Infrastructure/Migrations/20261130171537_OrderCurrencyAndCheckout.cs
└── Sales.Api/Endpoints/{Orders,Customers,OrderWorkspace}/              # response fields
tests/
├── UnitTests/BuildingBlocks/Monetary/, Catalog/PriceTypes/, Sales/Domain/OrderCheckoutTests.cs, OrderLinePricingTests.cs
├── IntegrationTests/Catalog/PriceTypes/                                 # API (InMemory) and re-stamp (PostgreSQL)
└── IntegrationTests/Sales/Persistence/Workspace/WorkspaceCheckoutSplitPostgresTests.cs, WorkspacePricingTests.cs
```

## Rollout and rollback

1. Deploy runs the migrate job first (both migrations; additive, the old release keeps working).
2. Staff check «Типи цін» against 1C; a type 1C adds later gets its currency by `$` and may need a change.
3. kedr-web syncs the contract and ships the admin changes.
4. A workspace quote open during the deploy answers `quote_changed` once (the fingerprint now has the currency); the manager confirms the new quote.
5. The old mobile app no longer sees dollar prices (it would show them as hryvnias).

Rollback: deploy the previous release (it ignores the new columns); `Down` of both migrations puts prices back to UAH and drops the columns if needed. Orders made in dollars stay correct in 1C.

## Final audit (2026-11-30)

Checked against the quality targets, module, database, idempotency and rate limit rules, and the folder axiom.

| ID | Severity | Status | Finding | Change and evidence |
| --- | --- | --- | --- | --- |
| AF-010-01 | Low | accepted | A currency change racing a running 1C price sync may leave a price in the old currency until the next sync. | Rare admin action; the hourly sync stamps from the type again. |
| AF-010-02 | Low | accepted | `ReadCacheTests` requires a cache drop for catalog commands; the currency change drops none. | The cached public reads hold only the retail type, which stays UAH (R-02); exception recorded in `ReadCacheTests`. |
| AF-010-03 | Low | fixed | The 1C price job logged a warning per price of an unknown price type (thousands of lines for one new type). | One warning per run listing the type ids; `PriceImportTests` pass. |

PostgreSQL tests (`PriceTypeCurrencyPostgresTests`, `WorkspaceCheckoutSplitPostgresTests`) need Docker and run in CI.
