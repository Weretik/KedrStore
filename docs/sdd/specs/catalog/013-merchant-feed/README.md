# Catalog 013: product feed for Google Merchant Center

**Status:** implemented 2026-12-02. **Owner module:** Catalog. **Feature card:** [Public site models](../../../features/catalog/public-site-models.md).

## Goal

The owner wants Kedr's products shown for free on the Google «Shopping» tab (owner, 2026-12-02; paid ads are not needed). Google Merchant Center takes a product feed; the public site (kedr-web) publishes it at `classkedr.com.ua/feeds/google-merchant.xml` and builds it from one backend read. This spec is that read, and the 1C «Производитель» stored as the brand (owner, 2026-12-02: «делай производителей поле»).

**Out of scope:** the XML format and the addresses (kedr-web builds them), paid ads, editing the manufacturer in the admin (1C owns it), the Merchant Center account itself.

## Rules

- R-01 **Which products.** Every product the public site shows ([PublicModelCatalog](../../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Shared/Public/PublicModelCatalog.cs): exported to the site, in a public category, an accepted model's products in the model's category) that has a retail price above zero and a photo. A product whose shown category is closed from search («Закрити від пошуку», spec 011 R-01, which also holds «Товари, виведені з асортименту») stays out, as it stays out of the sitemap.
- R-02 **What each item carries.** The 1C code (the feed id), the brand (R-06), the product name of the language, the model slug and the product's axis values (`selection`), so the site links straight to the page that shows the product, `groupId` (the model slug when an accepted model has more than one on-site product, else `null`), the photo, the retail price in UAH (price type of `Catalog:Pricing:RetailPriceTypeId`, as on the site), stock by the catalog rule, and the shown category path from the root.
- R-03 **Description.** The model text the admin wrote, in this order: the search description, the short description, the full description; Russian falls back to Ukrainian field by field, as on the model page. Empty when none is written: the site then makes a temporary one from the name, category and code (owner, 2026-12-02: texts are being written over time, and such products still go into the feed).
- R-04 **Order and size.** Items are ordered by 1C code, so two reads of an unchanged catalogue are equal. The read uses the shared public catalogue (2-minute cache), not a new query per product; a few thousand items fit one answer.
- R-05 **Access.** `GET api/catalog/{lang}/merchant-feed`, anonymous. It returns the whole catalogue in one answer, so it is an export: policy `HeavyOperation` (rate limit rules). The site caches the feed for hours, so Google's daily fetch reaches the API rarely.
- R-06 **Brand.** `Product.Manufacturer` keeps 1C's «Производитель» (already in the `GetProducts` answer, until now dropped): trimmed, cut to 100 characters so a long text never stops the sync, empty when 1C has none. The product sync writes it on create and update; it is a 1C-owned field like the name. The feed sends it as `brand`, `null` when empty (Google accepts items without a brand for goods without a barcode).
- R-07 **Own address.** The link must open this very product, or Merchant Center sees another price and title. A product of an accepted model with several on-site products goes into the feed only when it has axis values and no other product of the model has the same ones; otherwise the model page shows another product, and the admin «Перевірка» is where such a model is fixed.

## Scenarios

- SC-01 A product with a price, a photo and stock is in the feed with its model's text and the address of its variant.
- SC-02 A product without a price or without a photo is not in the feed.
- SC-03 A product of a category closed from search is not in the feed.
- SC-04 A product of a model without texts is in the feed with an empty description.

## File-role map

| Role | File |
| --- | --- |
| Domain and sync | `Catalog.Domain/Products/Product.cs` (`Manufacturer`, `ManufacturerMaxLength`), `OneCSync/Mapping/CatalogMapper.cs`, `OneCSync/Source/ProductRowOneCDto.cs`, `OneCSync/Jobs/SyncOneCProductDetailsJob.cs`, `ProductConfiguration` |
| Contract | `Catalog.Contracts/SiteModels/Public/PublicMerchantFeedDtos.cs` |
| Query | `Features/SiteModels/Queries/GetPublicMerchantFeed/` (query, validator, handler, `MerchantFeedItems` that selects and maps) |
| Endpoint | `Catalog.Api/Endpoints/SiteModels/GetPublicMerchantFeed/` |
| Data | migration `20261202184800_ProductManufacturer` |
| Tests | unit `MerchantFeedItemsTests`, `CatalogSoftDeleteAndContentTests` (manufacturer), `ImportSyncTests` (mapping); integration `PublicSiteModelsApiTests.MerchantFeed_*` |

## Data and rollout

One defaulted column `catalog."Products"."Manufacturer"` (empty); nothing is rewritten, so the previous release keeps working. The next product sync fills it and moves each product's `UpdatedAt` once. Deploy the backend before kedr-web. Rollback: Down drops the column; without the endpoint the site's feed then answers 503 and Google keeps the previous items for a while.

## Evidence

Unit `MerchantFeedItemsTests` (7: SC-01–SC-04, R-03 fallback, R-04 order, R-07 own address), `CatalogSoftDeleteAndContentTests` (manufacturer trimmed, cut, no change on repeat), `ImportSyncTests` (mapping). Integration `PublicSiteModelsApiTests.MerchantFeed_*` (HTTP answer, 400 for an unknown language, `HeavyOperation` wins over the group's `PublicRead`). Architecture tests 74/74, `OpenApiDocumentRulesTests`, `ApiContractTests`, `RateLimitCoverageTests` pass; `check_doc_links.py` and `check_module_maps.py` pass.

## Final audit (2026-12-02, backend-code-audit, scope: this change)

Quality targets read first: reads P95 328 ms against 1 s (2026-11-19), about 2 330 products. The feed reads the shared public catalogue (2-minute cache, already loaded for model pages) and maps it in memory: one answer of a few hundred kilobytes, read by the site a few times a day, so no target moves.

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-01 | Medium | A product of a model whose axis values do not tell it from another product got the model address, which opens another product: Merchant Center would see a wrong price and title. | Fixed: R-07, test `ModelProductWithoutItsOwnAxisValues_IsLeftOut_R07`. |
| AF-02 | Low | The group's `PublicRead` and the endpoint's `HeavyOperation` were both on the route, and no test said which one applies. | Fixed: the API test asserts `HeavyOperation`. |
| AF-03 | Info | The first product sync after the deploy writes the manufacturer of every product, so each product's `UpdatedAt` moves once. The sitemap takes its dates from model cards, not products. | Accepted, documented in «Data and rollout». |

Checked without findings: module boundaries (Catalog only; the contract DTO in `Catalog.Contracts`), CQRS (the query reads the read-side catalogue, no aggregate; the manufacturer changes only through `Product.Create` and `UpdateFromOneC`), validation (`SupportedLanguage`), folder axiom (architecture tests), database (one extra column in the existing join, no query per product, additive migration with a default keeps the previous release working), idempotency (a read; the sync stays an upsert), rate limit (`HeavyOperation` named), OpenAPI rules, no new ADR or C4 element (Google reads the site, not the API).
