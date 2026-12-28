# KedrStore backend feature map

**Static code check completed:** 2026-10-16 for earlier features; the Admin order workspace was checked on 2026-10-21. This map shows HTTP and job scenarios that actually exist, grouped by module. Each description explains the flow, components, data, and relationships. [SDD](../specs/README.md) holds decisions and delivery history; [architecture](../architecture/README.md) holds common boundaries. When adding a feature or changing its structure, update its description and this index in the same change.

See the feature card's “Code structure” section for actual file paths and roles, “Structure diagram” for the flow between parts, and “Tests” for the related test files and a focused run command.

## Catalog

- [Catalog categories](catalog/categories.md) — public list and details by slug, admin reads, and managing the tree by hand (manual categories, move, order, models).
- [Public products](catalog/public-products.md) — anonymous lists by language/category and details by slug.
- [Public site models](catalog/public-site-models.md) — anonymous model cards with filters, search, the model page, old product addresses (spec 007 stage 5), and the Google Merchant feed products (spec 013).
- [Documents of a site model](catalog/model-documents.md) — PDF files staff attach to a model (upload, titles, order) and visitors download on its page (spec 016).
- [Admin products](catalog/admin-products.md) — paged lists with server filters (including `withoutPhoto` and `hasStock`), full list, product details by slug, «Показувати на сайті» that wins over 1C, and the Excel export.
- [Product photos and schemes](catalog/product-media.md) — photos in order and a scheme linked from the media library, auto-link in the CDN sync run.
- [1C catalog import](catalog/one-c-import.md) — background import of categories, product details, prices, price types, and stock.
- [Price types and their currency](catalog/price-types.md) — admin «Типи цін»: the 1C price types with the currency staff set (`UAH` or `USD`), re-stamping the type's prices (spec sales/010).
- [Warehouses and stock by warehouse](catalog/warehouses.md) — admin «Склади» with our descriptions, and what each 1C warehouse holds of a product (spec 017).
- [Retail prices from an Excel file](catalog/retail-price-file.md) — the owner's 1C price list sets the site's retail price type (11) by code, optionally locked from the 1C price sync (spec 010).
- [Catalog attributes](catalog/attributes.md) — attribute dictionary, product attribute values, review state, the CSV import, and variant groups with their admin API, and the site models (spec 007) with theirs.
- [Product and stock projection](catalog/stock-projection.md) — separate read model for product lists and its updates.

## Sales

- [Manager orders and 1C](sales/admin-orders.md) — order creation, reading, synchronization status, and retry.
- [Admin order workspace](sales/admin-order-workspace.md) — separate protected operations for search, customer prices, server-side quoting with per-unit discounts and markups, checkout, and saved drafts in React Admin.
- [Site quick order](sales/quick-order.md) — public `POST /api/orders`, kept in `sales."QuickOrders"` and sent to the managers' Telegram chat as an Excel file, and turned into an order to 1C on the retail counterparty; Admin «Замовлення з сайту»: list, detail, Telegram delivery state and resend (`/api/admin/quick-orders`).
- [Customers and counterparties](sales/customers.md) — Admin counterparty list and details, local synchronization with 1C.
- [1C employees](sales/one-c-employees.md) — admin «Співробітники 1С»: a nightly copy of the 1C employee list (spec 012).
- [Manager catalog](sales/manager-catalog.md) — authorized sales product list.

## Content

- [Site articles](content/articles.md) — public article reads with cached covers, and Manager/Admin article management.
- [Company contacts](content/company-contacts.md) — the sales phone, email, messengers, map, and city every site page shows; Manager/Admin edit.
- [Company requisites](content/company-requisites.md) — ФОП, code, IBAN and bank for the requisites page; permission «Реквізити», every change logged.
- [Site documents](content/legal-documents.md) — offer, privacy, returns and delivery texts with numbered editions and «Редакція від».
- [Site gallery](content/gallery.md) — media-library photos and YouTube videos by link, ordered, with optional uk/ru titles and captions.
- [Home page FAQ and brands](content/home-blocks.md) — home FAQ in uk/ru and brands with media-library logos, ordered.
- [Page «Співпраця»](content/wholesale-page.md) — the wholesale offer texts in uk/ru: hero, company, three steps, questions.
- [Search texts of the site pages](content/page-seo.md) — optional uk/ru search title and description of eleven site pages; the site keeps its own otherwise.
- [Site SEO settings](content/site-seo-settings.md) — Google Analytics, Tag Manager, Search Console and Bing codes and the link-preview picture every site page carries.
- [Site redirects](content/site-redirects.md) — «Переадресації»: old address → new address, which the site answers with a 301; staff read, only «SEO-адмін» edits.
- [Refresh the site now](content/site-refresh.md) — «Оновити сайт зараз»: asks the public site to drop its cached content and catalog.

## Media

- [Media library](media/media-library.md) — CDN pictures in virtual folders: upload, replace, rename, move, Admin-only delete, and the job that registers files already on the CDN.

## Work

- [Staff tasks and the activity log](work/staff-work.md) — own board «Мої задачі», a task from the administrator, the automatic change log, and the work report.

## Reports

- [Sales analysis](reports/sales-analysis.md) — upload of the 1C sales report by month, «Продажі по місяцях», «Провисання та понаднормові продажі», and linking report names with Admin products and clients.
- [Stock and purchase analysis](reports/stock-analysis.md) — upload of the 1C movement report «Рух товарів», matching sales names with 1C codes, slow stock, overbought and underbought, what to buy, turnover, discrepancies, importance × stability and a product's stock block.
- [Sales insights over two years](reports/sales-insights.md) — year over year by product or buyer, new, returned, lost and regular buyers of a period, ABC classes and buyer concentration, seasonality of products, and what else to offer a buyer, in dollars.

## Scheduling

- [Background tasks «Фонові задачі»](platform/background-tasks.md) — one scheduler tick, schedules in the database, last results and «Запустити зараз» for Admin.

## Identity

- [User session](identity/session.md) — browser cookie login, mobile token login and refresh, logout, and me.
- [Staff accounts](identity/staff-accounts.md) — administrators create, block, and give any staff role to staff accounts.
- [Staff roles and permissions](identity/staff-roles.md) — «Ролі та доступ»: roles with view, edit and delete per admin section and special actions, checked on every staff endpoint; only «SEO-адмін» changes SEO.
- [Staff profile and avatars](identity/staff-profile.md) — own profile (name, avatar; admins also email and password), avatars on the CDN, manager edits on the Users page.

## Platform

- [Migrations and seed](platform/database-migration.md) — separate job that changes the schema and initial data.
- [Admin «Огляд» data](platform/admin-overview.md) — orders, catalog and content problems for the admin home page, one read endpoint per module.
- [Offline app data snapshots](platform/mobile-offline-sync.md) — whole catalog and customers for the offline manager app, with `ETag`/`304` and compression.
- [Request tracing and log correlation](platform/request-tracing.md) — production requests as traces in Google Cloud Trace, JSON logs linked to them.
- [«SEO-огляд» data](platform/seo-review.md) — category, model and article pages whose search texts need work, one read endpoint per module.
- [Read cache (HybridCache)](platform/read-cache.md) — expensive public reads kept in memory for a short time, dropped by tag after a command; today the category tree.

Planned capabilities from SDDs and technical classes without separate scenarios are not shown here as completed features.
