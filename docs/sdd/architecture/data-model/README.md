# KedrStore database map

**Checked:** 2026-11-18 against the EF Core `DbContext` types, configurations, and snapshots under `src/`. This is the model structure in the repository, not confirmation that migrations have been applied in a particular environment.

Every module keeps its tables and its migration history in its own schema; nothing lives in `public` (architecture test `ModuleDataIsolationTests.EveryTableLivesInAModuleSchema`). Catalog, Sales, and Identity moved there on 2026-11-18; `public."__EFMigrationsHistory"` keeps their old history rows for one release so a rollback still finds them.

```text
KedrStore PostgreSQL
└── schema catalog
    └── Catalog / CatalogDbContext — 26 tables
        ├── Categories
        │   ├── ProductCategories          # category tree, slug, names, site names, search mark, soft delete
        │   ├── CategoryContents           # SEO text per category and language
        │   ├── CategoryFaqItems           # FAQ of one content row
        │   └── CatalogSlugHistory         # former product and category slugs
        ├── Products and prices
        │   ├── Products                   # product and CategoryId, photo/scheme cache
        │   ├── ProductMedia               # photo and scheme links to media files
        │   ├── ProductPrices              # product prices
        │   ├── Warehouses                 # 1C warehouses with our description
        │   ├── WarehouseStocks            # quantity of a product in a warehouse
        │   ├── ProductTranslations        # localized names
        │   └── PriceType                  # price types
        ├── Attributes
        │   ├── CatalogAttributes          # attribute definitions
        │   ├── CatalogAttributeValues     # allowed values
        │   ├── CatalogCategoryAttributes  # attributes of a category
        │   ├── CatalogProductAttributeValues # a product's values
        │   ├── CatalogProductAttributeReviews # values waiting for review
        │   ├── CatalogAttributeAliases    # import aliases
        │   ├── CatalogAttributeAliasMeanings # what an alias means
        │   └── CatalogAttributeAliasCategoryValues # alias meaning per category
        ├── Models (product groups)
        │   ├── CatalogProductGroups       # a model
        │   ├── CatalogProductGroupTexts   # localized model texts
        │   ├── CatalogProductGroupDocumentLists # a model's document list, its version
        │   ├── CatalogProductGroupDocuments # PDF files of a model
        │   ├── CatalogProductGroupAxes    # axes that tell members apart
        │   └── CatalogProductGroupMembers # products of a model
        ├── List projection
        │   └── ProductListProjections     # denormalized product reads
        └── __EFMigrationsHistory          # Catalog migration history
└── schema sales
    └── Sales / SalesDbContext — 13 tables
        ├── Customers
        │   ├── Counterparties             # counterparties
        │   └── CounterpartyCategoryPriceTypes # price type by category
        ├── Orders and 1C
        │   ├── Orders                     # orders
        │   ├── OrderLines                 # order lines
        │   ├── OrderIdempotencyRecords    # duplicate request protection
        │   ├── OrderSyncRetryAudits       # retry audit
        │   ├── OrderDrafts                # saved drafts without order number
        │   ├── OrderDraftLines            # draft lines
        │   └── OrderDraftIdempotencyRecords # duplicate draft creation protection
        ├── Site orders
        │   ├── QuickOrders                # orders from the site and their Telegram delivery state
        │   └── QuickOrderItems            # their cart lines
        ├── OneCEmployees                  # copy of the 1C employee list
        ├── OutboxMessages                 # messages sent after the commit: orders to 1C, Telegram, Identity deletions (platform spec 006)
        └── __EFMigrationsHistory          # Sales migration history
└── schema identity
    └── Identity / AppIdentityDbContext — 9 tables
        ├── Access and sessions
        │   ├── AspNetUsers                # users
        │   ├── AspNetRoles                # roles
        │   ├── AspNetUserRoles            # role assignments
        │   ├── AspNetUserClaims           # user claims
        │   ├── AspNetRoleClaims           # role claims
        │   ├── AspNetUserLogins           # external logins
        │   ├── AspNetUserTokens           # tokens
        │   ├── AppRefreshSessions         # refresh sessions
        │   └── DataProtectionKeys         # ASP.NET Data Protection keys
        └── __EFMigrationsHistory          # Identity migration history
└── schema content
    └── Content / ContentDbContext — 8 tables
        ├── Articles                      # slug, date, publication flag, cover version
        ├── ArticleTranslations           # uk/ru title, excerpt, sanitized body, search title and description
        ├── ArticleCovers                 # cover WebP bytes
        ├── CompanyContacts               # the one row of site contacts, shop address and hours
        ├── CompanyRequisites             # the one row of payment requisites
        ├── CompanyRequisitesChanges      # who changed requisites, when, old → new (jsonb)
        ├── LegalDocumentVersions         # offer/privacy/returns/delivery editions: draft, published, archived
        ├── LegalDocumentTexts            # uk/ru title and sanitized body of an edition
        └── __EFMigrationsHistory         # Content migration history
└── schema media
    └── Media / MediaDbContext — 2 tables
        ├── MediaFolders                  # virtual folders with an optional parent
        ├── MediaFiles                    # CDN key, display name, type, size, folder
        └── __EFMigrationsHistory         # Media migration history
└── schema work
    └── Work / WorkDbContext — 2 tables
        ├── WorkTasks                     # a staff member's own tasks: title, state, result
        ├── WorkActivities                # automatic log of admin changes, repeats merged
        └── __EFMigrationsHistory         # Work migration history
└── schema reports
    └── Reports / ReportsDbContext — 10 tables
        ├── SalesMonths                   # one uploaded month of the 1C sales report: period, file name
        ├── SalesLines                    # one product of one buyer in a month: quantity, turnover, currency
        ├── NameLinks                     # report name → Admin product or client 1C code, automatic or manual
        ├── SalesUploads                  # a report file in the background queue: status, result or reason
        ├── StockMonths                   # one uploaded month of the 1C movement report: period, running or whole
        ├── StockRows                     # one 1C code in a month: start, in, out, end, group
        ├── StockUploads                  # a movement file in the background queue: status, result or reason
        ├── CodeLinks                     # sales product name → 1C code or «Не товар», by hand
        ├── HiddenStockCodes              # movement codes marked «Не потрібен»
        ├── OutboxMessages                # Reports outbox: «upload queued» → run the processing task
        └── __EFMigrationsHistory         # Reports migration history
└── schema scheduling
    └── Scheduling / SchedulingDbContext — 2 tables
        ├── ScheduledTasks                # schedule, on/off and last results of each background task
        ├── ScheduledTaskRuns             # one run: claimed, started, finished, result
        └── __EFMigrationsHistory         # Scheduling migration history
```

## Open only the relevant part

| Question | Document | Related feature |
| --- | --- | --- |
| Category tree | [Categories](catalog-categories.md) | [Catalog categories](../../features/catalog/categories.md) |
| Products, translations, and prices | [Products and prices](catalog-products.md) | [Public products](../../features/catalog/public-products.md), [1C import](../../features/catalog/one-c-import.md) |
| List and stock data | [List projection](catalog-stock-projection.md) | [Product projection](../../features/catalog/stock-projection.md) |
| Product photos and schemes | [Products and prices](catalog-products.md) | [Product photos and schemes](../../features/catalog/product-media.md) |
| Counterparties and their prices | [Customers](sales-customers.md) | [Customers and counterparties](../../features/sales/customers.md) |
| Orders, drafts, and sync | [Orders](sales-orders.md) | [Manager orders](../../features/sales/admin-orders.md), [Admin workspace](../../features/sales/admin-order-workspace.md) |
| Site orders and their Telegram delivery | [Orders](sales-orders.md#site-orders) | [Site quick order](../../features/sales/quick-order.md) |
| Users and sessions | [Access and sessions](identity-access.md) | [User session](../../features/identity/session.md) |
| Site articles, company contacts, requisites, documents, gallery, home page blocks, the page «Співпраця» and search texts of the site pages, site redirects | [Content](content-articles.md) | [Site articles](../../features/content/articles.md), [Company contacts](../../features/content/company-contacts.md), [Company requisites](../../features/content/company-requisites.md), [Site documents](../../features/content/legal-documents.md), [Site gallery](../../features/content/gallery.md), [Home page FAQ and brands](../../features/content/home-blocks.md), [Page «Співпраця»](../../features/content/wholesale-page.md), [Search texts of the site pages](../../features/content/page-seo.md), [Site redirects](../../features/content/site-redirects.md) |
| Library folders and CDN files | [Media](media-library.md) | [Media library](../../features/media/media-library.md) |
| Staff tasks and the activity log | [Work](work-tasks.md) | [Staff tasks and the activity log](../../features/work/staff-work.md) |
| Uploaded sales reports, their upload queue and name links | [Reports](reports-sales.md) | [Sales analysis](../../features/reports/sales-analysis.md) |
| Uploaded movement months, their upload queue, code links and hidden codes | [Reports stock](reports-stock.md) | [Stock and purchase analysis](../../features/reports/stock-analysis.md) |
| Background tasks and their runs | [Scheduling](scheduling-tasks.md) | [Background tasks](../../features/platform/background-tasks.md) |

Each EF model table is described in exactly **one** document above. Physical FKs are shown in its ER diagram; ID references without an FK are explained separately. `__EFMigrationsHistory` is an infrastructure table and is not one of the EF model tables; its presence in a specific environment depends on applied migrations. After a schema change, update the relevant document and this tree only if the table list or placement changed.
