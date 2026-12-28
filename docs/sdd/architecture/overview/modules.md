# Module map

Every module has Api, Application, Contracts, Domain, and Infrastructure projects, and an optional `Mcp` project when it offers tools to AI clients (none does yet, [AI adapters](../../standards/module-rules.md#ai-adapters-inbound-and-outbound)). Another module may use only its `Contracts` ([communication rules](../../standards/module-rules.md#communication-between-modules)). Each section lists the module's projects, its aggregates (only the roots carry `IAggregateRoot` and get a repository; children change through the root, [DDD rules](../../standards/module-rules.md#domain-model-ddd)), and what its `Contracts` project offers today.

## Catalog

Layers: Catalog.Api, Catalog.Application, Catalog.Contracts, Catalog.Domain, Catalog.Infrastructure.

Aggregates (root → children): `Product` → translations; `ProductCategory`; `ProductGroup` (site model) → axes; `CatalogAttribute` → values; `AttributeAlias` → category values and meanings; `PriceType`; `Warehouse`. Own records edited on their own: `ProductPrice`, `WarehouseStock` (written by the 1C sync), `CategoryContent`, `ProductGroupText`, `ProductGroupMember`, `CategoryAttribute`, `ProductAttributeValue`, `ProductAttributeReview`; append-only log: `SlugHistoryEntry`.

`Catalog.Contracts` offers `ICatalogProductListReader`, `ICatalogSalesReader`, `ICatalogReferenceDataReader`, `ICatalogProductNames` (product codes and names for Reports), pricing options, and API DTOs; Catalog.Infrastructure implements them (`AddCatalogContracts()`).

Owns catalog products, categories, price types, translations, 1C warehouses with their stock, the product-list projection, order-creation integration, 1C synchronization, and public/admin catalog reads.

## Sales

Layers: Sales.Api, Sales.Application, Sales.Contracts, Sales.Domain, Sales.Infrastructure.

Aggregates (root → children): `Order` → lines; `OrderDraft` → lines; `Counterparty`; `OneCEmployee`. Own records written by the 1C sync: `CounterpartyCategoryPriceType`.

`Sales.Contracts` offers `ICounterpartyNames` (client codes and names), which Reports uses; Sales.Infrastructure implements it.

Owns sales customers and counterparties, the copy of the 1C employees, pricing policy, manager and site orders, the order workspace, and sending orders to 1C (outbox lane `one-c-orders`) and Telegram. It consumes Catalog only through `Catalog.Contracts` (products, stock, category parents, and prices through `ICatalogSalesReader`; category and price type names through `ICatalogReferenceDataReader`) and Identity through `Identity.Contracts` (counterparty account provisioning).

## Content

Layers: Content.Api, Content.Application, Content.Contracts, Content.Domain, Content.Infrastructure.

Aggregates (root → children): `Article` → legacy cover; `CompanyContacts`; `CompanyRequisites`; `LegalDocumentVersion`; `GalleryItem`; `HomeBrand`; `HomeFaqItem`; `PageSeo`; `SiteRedirect`; `SiteSeoSettings`; `WholesalePage`. Append-only log: `CompanyRequisitesChange`.

`Content.Contracts` offers nothing yet; no other module uses Content.

Owns site content written in the admin: articles, company contacts, requisites, the versioned site documents (offer, privacy, returns, delivery) and the site gallery now, other site texts later. Its tables live in the PostgreSQL schema `content` with their own migration history. Gallery photos are stored as `MediaFileId` values; Content.Infrastructure reads their URLs through `Media.Contracts` (no table, join or foreign key across modules).

## Media

Layers: Media.Api, Media.Application, Media.Contracts, Media.Domain, Media.Infrastructure.

Aggregates: `MediaFile`, `MediaFolder`.

Owns the picture library on the CDN: virtual folders, file records with CDN keys, uploads over FTP, and the CDN sync job. Its tables live in the PostgreSQL schema `media` with their own migration history; it does not reference other modules. Other modules link to library files by `MediaFileId` and read them through `IMediaFileLookup` in Media.Contracts (URL, file name, size), implemented by Media.Infrastructure. PDF documents other modules offer for download are stored through `IMediaDocumentStore` and stay out of the picture library.

## Work

Layers: Work.Api, Work.Application, Work.Contracts, Work.Domain, Work.Infrastructure.

Aggregates (root → children): `WorkTask` → steps. Append-only log: `WorkActivity`.

`Work.Contracts` offers nothing yet; no other module uses Work.

Owns the staff members' own tasks and the automatic log of their admin changes (spec work/001). Its tables live in the PostgreSQL schema `work` with their own migration history; users are Identity user IDs as values. The log is written by `WorkActivityMiddleware` in Work.Api after every successful admin change, so other modules neither reference nor call Work.

## Reports

Layers: Reports.Api, Reports.Application, Reports.Contracts, Reports.Domain, Reports.Infrastructure.

Aggregates (root → children): `SalesMonth` → lines; `NameLink`; `SalesUpload` (a report file in the background queue); `StockMonth` → rows; `StockUpload` (a movement file in the queue); `CodeLink`; `HiddenStockCode`.

`Reports.Contracts` offers nothing yet; no other module uses Reports.

Owns the owner's reports built from uploaded 1C reports: the sales report «Покупатель - Товар» by month, sales by month, products that sag or sell over the norm, and links of report names to Admin products and clients (spec reports/001), and the read-only sales insights over the stored months: year over year, new and lost buyers, ABC, seasonality and what to offer a buyer (spec reports/002), and the stock and purchase analysis from the uploaded 1C movement report «Рух товарів» joined with the sales by 1C code: slow stock, overbought and underbought, what to buy, turnover, discrepancies, importance × stability, sales names matched with codes and codes the catalog lacks (spec reports/003). Its tables live in the PostgreSQL schema `reports` with their own migration history. It reads product and client names only through `Catalog.Contracts` (`ICatalogProductNames`) and `Sales.Contracts` (`ICounterpartyNames`), behind its own `INameDirectory` port; links keep the 1C code as a value, with no foreign key. An upload only queues the file with its outbox message `reports.sales-upload-queued` or `reports.stock-upload-queued`; the handler asks `Scheduling.Contracts` (`IScheduledTaskRunRequests`) to run the task `reports-sales-uploads`, which `Host.Jobs` runs in the Cloud Run Job (R-13).

## Scheduling

Layers: Scheduling.Api, Scheduling.Application, Scheduling.Contracts, Scheduling.Domain, Scheduling.Infrastructure.

Aggregates: `ScheduledTask` (one per task of the code catalogue, with its `TaskSchedule` value). Append-only journal: `ScheduledTaskRun`.

`Scheduling.Contracts` offers `IScheduledTaskRunJournal`, which `Host.Jobs` uses to mark a run started and record its result, and `IScheduledTaskRunRequests`, with which another module asks for a run of its task like «Запустити зараз» (Reports, from its outbox handler).

Owns the background tasks «Фонові задачі»: the code list of tasks, their schedules in Kyiv time, the scheduler tick that runs the outbox and starts the Cloud Run Job `kedr-tasks`, and the run journal. Its tables live in the PostgreSQL schema `scheduling`. The task runners themselves are the existing Catalog, Sales, Media and Reports jobs in `Host.Jobs`.

## Identity

Layers: Identity.Api, Identity.Application, Identity.Contracts, Identity.Domain, Identity.Infrastructure.

Owns identity persistence, staff roles with their permissions (spec identity/003, ADR-0020: `StaffRoles` table, the permission catalog, the authorization handler every staff endpoint goes through), session/current-user services, and seed data. `Identity.Contracts` holds `PermissionCodes`, `PolicyNames`, `RoleNames`, and `IImportedCounterpartyIdentityProvisioningService`; other modules reference only it and put permission codes on their endpoint groups with `BuildingBlocks.Api` `RequirePermission`. Business modules use permission/current-user abstractions rather than Identity EF types.

## BuildingBlocks

BuildingBlocks.Domain contains domain primitives. BuildingBlocks.Application contains Mediator behaviors, and result/validation support. BuildingBlocks.Infrastructure contains shared adapter implementations. This is technical foundation, not a fourth business module.

Before adding or duplicating shared primitives, read the [BuildingBlocks guide](../platform/building-blocks/README.md).
