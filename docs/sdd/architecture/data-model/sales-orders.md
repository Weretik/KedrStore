# Sales — orders and 1C: data

**Source:** [Sales snapshot](../../../../src/Modules/Sales/Sales.Infrastructure/Migrations/SalesDbContextModelSnapshot.cs) and [configurations](../../../../src/Modules/Sales/Sales.Infrastructure/Persistence/), checked 2026-11-30. [Back to database map](README.md) · [orders feature](../../features/sales/admin-orders.md).

| Table | PK | Purpose and important fields |
| --- | --- | --- |
| `Orders` | `Id` | Order: `CounterpartyId` (FK), `OrderNumber`, `CreatedAt`, `Comment`; `DeliveryDate` (`date`, null when no day was chosen, [spec sales/011](../../specs/sales/011-order-delivery-date-and-employee/README.md)); `Currency` (`char(3)`, `UAH` or `USD`, default `UAH`; every amount of the order is in it) and `CheckoutId` (`uuid`, null for orders made before [spec sales/010](../../specs/sales/010-price-type-currency-split-orders/README.md), from the old create and from site orders; the orders of one workspace checkout share it; filtered index `IX_Orders_CheckoutId`); 1C answer `OneCDocumentNumber` + `OneCAcceptedAtUtc` or `OneCRejection` + `OneCRejectedAtUtc`; `OneCMessageId` (unique) is the id of its `sales."OutboxMessages"` row, which holds attempts and errors ([platform spec 006](../../specs/platform/006-transactional-outbox/README.md)). |
| `OrderLines` | `Id` | Lines: `OrderId` (FK), `ProductId`, `ProductName`, `Quantity`, `Amount` (final, including any adjustment), `PriceAdjustment` (per unit in the order's currency, discount < 0, markup > 0, default 0). |
| `OrderIdempotencyRecords` | `Id` | Request key and hash; `OrderId` (FK, the first order of the checkout); `CheckoutId` (all orders of a checkout, so a replay returns them); expired rows are deleted on each order create (index on `ExpiresAtUtc`). |
| `OrderSyncRetryAudits` | `Id` | Manual retry audit: `OrderId`, previous state, reason, who and when. |
| `OrderDrafts` | `Id` | Separate saved drafts: `CounterpartyId` (FK), `Title`, `Note`, `Version`, creation/update times; no Order number. |
| `OrderDraftLines` | `Id` | Lines: `DraftId` (FK), `ProductId`, positive `Quantity`, `PriceAdjustment` (per unit in the line's price type currency, default 0; a draft may mix currencies); `DraftId/ProductId` pair is unique. |
| `OrderDraftIdempotencyRecords` | `Id` | Draft creation request key and hash, `DraftId` (FK). |

```mermaid
erDiagram
    Counterparties ||--o{ Orders : "CounterpartyId FK"
    Orders ||--o{ OrderLines : "OrderId FK"
    Orders ||--o| OrderIdempotencyRecords : "OrderId FK"
    Orders ||--o{ OrderSyncRetryAudits : "OrderId"
    Counterparties ||--o{ OrderDrafts : "CounterpartyId FK"
    OrderDrafts ||--o{ OrderDraftLines : "DraftId FK"
    OrderDrafts ||--o| OrderDraftIdempotencyRecords : "DraftId FK"
```

`OrderLines.ProductId` references a Catalog product by ID without a physical FK in the Sales snapshot. `Orders.OneCMessageId` points to the outbox row without a physical FK, because the outbox deletes processed rows after 30 days. See [customer data](sales-customers.md) for `Counterparties`.

## Site orders

[Spec sales/009](../../specs/sales/009-site-orders-in-admin/README.md) · [site quick order feature](../../features/sales/quick-order.md).

| Table | PK | Purpose and important fields |
| --- | --- | --- |
| `QuickOrders` | `Id` (uuid, the site's `Idempotency-Key`) | An order sent from the site: `FirstName`, `Phone`, `Comment` (nullable, 800; the buyer's comment) (personal data, kept like Sales orders, never logged), `PlacedAtUtc`, `Total` (copy of the cart, not a charge); Telegram delivery `TelegramSentAtUtc`, `TelegramLastAttemptAtUtc`, `TelegramLastError`, `TelegramFailedAtUtc` (outbox gave up); `xmin` row version for the resend; `OneCOrderMessageId` (key of its `sales.quick-order-to-1c` outbox message, null before 2026-11-26) and `OneCOrderId` (FK to `Orders`, set null on delete: the order made for 1C). Indexes: `IX_QuickOrders_PlacedAtUtc_Id` (list), trigram `IX_QuickOrders_FirstName_trgm` and `IX_QuickOrders_Phone_trgm` (search), partial `IX_QuickOrders_Problem` (not delivered with an error or given up). |
| `QuickOrderItems` | `Id` | Cart lines: `QuickOrderId` (FK, cascade), `ProductId` (text the site sent, no Catalog reference), `Title`, `UnitPrice`, `Quantity`. |

```mermaid
erDiagram
    QuickOrders ||--|{ QuickOrderItems : "QuickOrderId FK"
    QuickOrders }o--o| Orders : "OneCOrderId FK"
    QuickOrders ||--o| OutboxMessages : "same Id (type sales.quick-order-placed)"
```

The order's Telegram outbox message has the order's id, without a physical FK because the outbox deletes processed rows after 30 days; the order stays. Migration `AddQuickOrders` copied the site orders that existed only in the outbox at release time.
