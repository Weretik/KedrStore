# Feature specifications

## Existing specifications

This is an index of design decisions and delivery records; the [implemented feature map](../features/README.md) points to the architecture of current code. Check each work item's status in its README and in code.

| Module | Specifications |
| --- | --- |
| Catalog, [category search settings](catalog/011-site-search-settings/README.md) | [category metadata](catalog/001-category-presentation-metadata/README.md), [category reads](catalog/002-category-read-api/README.md), [missing photos](catalog/003-missing-product-photos/README.md), [Admin product details](catalog/004-admin-product-detail/README.md), [Admin product list](catalog/admin-product-list/README.md), [1C/Cosmos root](catalog/cosmos-one-c-root/README.md), [stock projection refresh](catalog/stock-projection-refresh/README.md), [stable URLs and category content](catalog/005-stable-urls-and-category-content/README.md), [attributes, variants, filters, and SEO](catalog/006-attributes-variants-filters/README.md), [site models and their attributes](catalog/007-site-models/README.md), [codes by category](catalog/008-code-decisions-by-category/README.md), [several meanings of a code](catalog/009-code-meanings/README.md), [retail prices from an Excel file](catalog/010-retail-prices-from-file/README.md), [category search settings](catalog/011-site-search-settings/README.md), [categories made by hand](catalog/012-manual-categories/README.md), [Google Merchant feed](catalog/013-merchant-feed/README.md), [show a product on the site by hand](catalog/014-manual-site-visibility/README.md), [export products to Excel](catalog/015-product-excel-export/README.md), [documents of a site model](catalog/016-model-documents/README.md), [warehouses and stock by warehouse](catalog/017-warehouses-and-stock/README.md) |
| Sales | [order creation and 1C](sales/001-admin-order-one-c-sync/README.md), [manager order reads](sales/002-manager-order-read-api/README.md), [customer reads](sales/003-customer-read-api/README.md), [Admin order workspace](sales/004-admin-order-workspace/README.md), [Admin order drafts](sales/005-admin-order-drafts/README.md), [workspace responsibility remediation](sales/006-admin-workspace-structure-remediation/README.md), [customer reconciliation with 1C](sales/007-customer-sync-reconciliation/README.md), [workspace customer prices and adjustments](sales/008-workspace-customer-prices-and-adjustments/README.md), [site orders in the Admin](sales/009-site-orders-in-admin/README.md), [price type currency and split checkout](sales/010-price-type-currency-split-orders/README.md), [delivery date and employee of a 1C order](sales/011-order-delivery-date-and-employee/README.md), [1C employees](sales/012-one-c-employees/README.md) |
| Content | [site articles](content/001-articles/README.md), [company contacts](content/002-company-contacts/README.md), [company requisites](content/003-company-requisites/README.md), [site documents](content/004-legal-documents/README.md), [site gallery](content/005-gallery/README.md), [home page FAQ and brands](content/006-home-blocks/README.md), [who changed it and refresh the site](content/007-admin-polish/README.md), [article cover on the CDN](content/008-article-cover-cdn/README.md), [page «Співпраця»](content/009-wholesale-page/README.md), [search texts of the site pages](content/010-page-seo/README.md), [site SEO settings](content/011-site-seo-settings/README.md), [article search texts and the shop address](content/012-article-seo-and-store-address/README.md), [site redirects](content/013-site-redirects/README.md) |
| Media | [media library for CDN photos](media/001-media-library/README.md) |
| Work | [staff tasks and the activity log](work/001-staff-tasks-and-activity/README.md) |
| Reports | [sales analysis from the 1C sales report](reports/001-sales-analysis/README.md) |
| Identity | [authentication and authorization rollout](identity/001-authentication-rollout/README.md), [roles and permissions edited in the Admin](identity/003-role-permissions/README.md), [SEO administrator](identity/004-seo-administrator/README.md) |
| Platform | [separate migration job](platform/001-database-migration-job/README.md), [test architecture](platform/002-test-architecture/README.md), [admin «Огляд» data](platform/003-admin-overview/README.md), [data snapshots for the offline mobile app](platform/004-mobile-offline-sync/README.md), [Minimal API endpoints and ProblemDetails errors](platform/005-minimal-api-problem-details/README.md), [transactional outbox](platform/006-transactional-outbox/README.md), [«Фонові задачі»: one scheduler, schedules in the database](platform/007-background-tasks/README.md), [«SEO-огляд»](platform/010-seo-review/README.md), [SEO MCP server (plan)](platform/011-seo-mcp-server/README.md) |

This directory contains requirements, design decisions, contracts, task records, and verification evidence for individual changes. Update the specification for a nontrivial behavior change before implementation. A status or plan in a specification alone does not prove that the behavior exists in code.

## Structure

```text
docs/sdd/specs/
└── <module>/<NNN>-<feature>/     specification of one feature
```

- Start new work with `backend-feature-spec` and the relevant [delivery rules](../standards/delivery-rules.md). A feature directory records the observable goal, scope, rules, scenarios, design, contracts, tasks, and verification evidence. Create only the artifacts needed for that change.
- If behavior changes in an existing specification, preserve completed task IDs and verification history. Assign `R-*` and `SC-*` to changed behavior, add traceability for changed scenarios and regression dependencies, and assign `TS-*` or `EN-*` to new tasks. Keep completed old task files as history; do not renumber them or rewrite their evidence. Migrate the entire old specification to a new format only when the user explicitly requests it.
- Store machine-readable public API contracts in [`docs/sdd/contracts/`](../contracts/README.md).
- For catalog terms related to doors, hardware, Cosmos, or 1C product data, use the [product glossary](../../product/glossary.md).

## Lifecycle

Draft → accepted → in progress → verified → complete.

Implementation must not silently diverge from the accepted specification. Record a dated change note with the reason, scope impact, and new verification.
