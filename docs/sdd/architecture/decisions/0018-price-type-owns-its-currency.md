# ADR-0018: The price type owns its currency; a checkout makes one order per currency

- Status: accepted
- Date: 2026-11-30 (owner's agreed brief for the feature «price type currency and split checkout»)
- Owner: Виталий (project owner)

## Context

Since 2026-11-30 several 1C price types hold dollar prices (1 «*ОПТ $», 3, 4 «МЕЛКИЙ ОПТ $», 6, 7, 8, 12 «РОЗНИЦА $», 14 «К-$»); the others stay in hryvnias. 1C sends a price per product and price type but no currency, and the SOAP protocol does not change. Every price in our database was stamped `UAH`, so the workspace showed dollar amounts as hryvnias.

A customer has a default price type and a price type per product category, so one cart can hold lines in both currencies. 1C takes an order's currency from the first line's price type, so one 1C order must hold lines of one currency.

## Alternatives considered

- Take the currency from the price type's name (`$`): rejected as the only source; names change in 1C and some dollar types have no `$`. It stays the guess for a type new from 1C.
- Ask 1C to send the currency: rejected for now; it needs a change of the 1C protocol, which the owner does not plan.
- Convert dollars to hryvnias at a rate: rejected; the business sells in the price's own currency and 1C keeps the rate.
- One order with mixed lines: rejected; 1C would read every line in the first line's currency.
- Currency stored on our price type, set by staff, and one order per currency per checkout (chosen).

## Decision

- `catalog."PriceType".Currency` (`UAH` or `USD`) belongs to us: staff set it in the admin «Типи цін»; the 1C sync changes only the name; a type new from 1C gets USD when its name holds `$`, otherwise UAH. Each `ProductPrice` takes its type's currency; changing a type's currency re-stamps its prices in the same transaction. The site's retail type (11) stays UAH (409).
- Amounts that carry a currency use the shared-kernel value objects in `BuildingBlocks.Domain/Monetary/` (`CurrencyCode`, `Money`, `MoneyTotals`): adding two currencies is an error, never a number; arithmetic is checked. Catalog moved off NodaMoney to them.
- No conversion anywhere: totals are kept per currency (UAH first), and a discount is entered in the line's currency with a floor of 1 unit of it.
- One workspace checkout (one `Idempotency-Key`) makes one order per currency, UAH first, in one transaction, each with its own outbox message to 1C; the orders share a `CheckoutId`, and the idempotency record points at it. The 1C comment names the currency and, when split, the paired order number.
- Site orders and the old `POST /api/admin/orders` stay UAH; a site order fails rather than send a non-UAH retail price as hryvnias. The mobile snapshot sends only UAH prices until the app learns currencies.

## Why

- The currency is a business fact staff know and 1C does not send; keeping it on the type gives one place to change it and one rule for every price.
- One order per currency is what 1C can read correctly without a protocol change.

## Consequences

- Migrations `PriceTypeCurrency` (Catalog: column, USD for the eight types, re-stamp) and `OrderCurrencyAndCheckout` (Sales: `Orders.Currency`, `Orders.CheckoutId`, record `CheckoutId`) are additive with a `UAH` default, so the previous release keeps working.
- The quote fingerprint includes each line's currency: a quote opened before the deploy answers `quote_changed` once.
- Dollar prices disappear from the old mobile app until it reads currencies.
- The workspace, orders, drafts and customer reads return `currency`; `totalAmount` of a quote or draft is legacy and covers UAH lines only.
- Spec: [sales/010](../../specs/sales/010-price-type-currency-split-orders/README.md). The C4 diagrams do not change: no new module, container or external system.
