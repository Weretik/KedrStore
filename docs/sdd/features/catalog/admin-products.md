# Admin products

**Static code check:** 2026-12-28. **Module:** Catalog.

Paged and full product lists, the Excel export, Admin product details by slug, deleted products, slug edit, and «Показувати на сайті». Photos and schemes are a separate card: [product photos and schemes](product-media.md).

## Structure and relationships

[AdminProducts endpoints](../../../../src/Modules/Catalog/Catalog.Api/Endpoints/Products/ProductsEndpoints.cs) dispatches reads to the [list handler](../../../../src/Modules/Catalog/Catalog.Application/Features/Products/Queries/GetAdminProductList/GetAdminProductListHandler.cs) or [details handler](../../../../src/Modules/Catalog/Catalog.Application/Features/Products/Queries/GetAdminProductBySlug/GetAdminProductBySlugHandler.cs). Lists apply server-side filters and search before counting and paging; boolean parameters distinguish missing, `true`, and `false`. `withoutPhoto=true` keeps rows whose cached photo is empty. `hasStock` filters by the actual 1C stock on Product (`true`: above zero, `false`: zero); it differs from `inStock`, the projection's site rule (hardware counts as in stock only above 2). Details combine the projection, Product, and category by slug, returning both names, scheme, and flags. HTTP product changes are not implemented here.

Both paged Admin lists return `categoryName` from the category's Ukrainian short name, accept `categoryId` including all descendants, and sort `CategoryAsc/CategoryDesc` before paging. The [tree traversal helper](../../../../src/Modules/Catalog/Catalog.Application/Features/Categories/Shared/Tree/CategoryTreeIds.cs) stops cycles with a visited-ID set. `GET /api/categories` provides the complete ordered lookup for the Admin selector. Changes are specified in the [category SDD](../../specs/catalog/admin-product-list/category-table-2026-10-19.md).

Soft-deleted products leave the projection, so ordinary lists never show them. With `deleted=true` (permission `extra.site-structure` only, otherwise `403`) the list reads [deleted products](../../../../src/Modules/Catalog/Catalog.Application/Features/Products/Queries/GetAdminProductList/DeletedAdminProducts.cs) directly, newest deletion first. `PUT /api/admin/products/{id}/slug` (`extra.seo`: «SEO-адмін» only) sets or regenerates the slug through the [slug command](../../../../src/Modules/Catalog/Catalog.Application/Features/Slugs/Commands/ChangeSlug/ChangeSlugHandler.cs); the old slug goes to history and the projection row follows.

«Показувати на сайті» ([spec 014](../../specs/catalog/014-manual-site-visibility/README.md)): `Product.ExportToSiteOneC` keeps what 1C sends, `Product.SiteVisibility` the admin's choice (`AsOneC`, `Shown`, `Hidden`), and `Product.ExportToSite` is the result that every reader (public catalogue, models, sitemap, Merchant feed, admin counts and filters) uses; only the root computes it ([Product.SiteVisibility.cs](../../../../src/Modules/Catalog/Catalog.Domain/Products/Product.SiteVisibility.cs)). The 1C sync writes only the 1C value. `PUT /api/admin/products/{id}/site-visibility` (`CanManageSiteCatalog`) goes through the [command handler](../../../../src/Modules/Catalog/Catalog.Application/Features/Products/Commands/SetProductSiteVisibility/SetProductSiteVisibilityHandler.cs), which rebuilds the list projection and the site models when the result changes. Details return `exportToSiteOneC` and `siteVisibility`; site model product rows return `siteVisibility`.

Excel export ([spec 015](../../specs/catalog/015-product-excel-export/README.md)): `GET /api/admin/products/export` (`HeavyOperation`) returns an `.xlsx` file with the ID, the Ukrainian name, «На сайті» (the result, a manual choice wins over 1C), «Новинка» and «Акція», for every product or for the `categoryIds` with their subcategories; an unknown category answers 400. The [handler](../../../../src/Modules/Catalog/Catalog.Application/Features/Products/Queries/ExportAdminProducts/ExportAdminProductsHandler.cs) reads the list projection, and the [writer](../../../../src/Modules/Catalog/Catalog.Infrastructure/Integrations/Excel/ClosedXmlProductExportWriter.cs) builds the workbook behind `IProductExportWriter`.

Every price of a product ([spec 017](../../specs/catalog/017-warehouses-and-stock/README.md) WS-08, WS-09): `GET /api/admin/products/{id}/prices` returns each price type with its amount and currency ([handler](../../../../src/Modules/Catalog/Catalog.Application/Features/Products/Queries/GetAdminProductPrices/GetAdminProductPricesHandler.cs)); the purchase price needs `extra.purchase-prices`. Stock by warehouse is [its own card](warehouses.md).

## Code structure

The tree lists verified entry points and key feature components; it does not include every supporting file.

```text
src/
└── Catalog/
    ├── Catalog.Api/Endpoints/Products/GetAdminProductsEndpoint.cs  # HTTP entry point
    ├── Catalog.Application/Features/Products/
    │   ├── GetAdminList/
    │   │   ├── DeletedAdminProducts.cs  # Admin and Seo deleted list
    │   │   ├── GetAdminProductListHandler.cs  # use-case handler
    │   │   └── GetAllAdminProductsHandler.cs  # use-case handler
    │   ├── Queries/ExportAdminProducts/  # Excel export: query, validator, handler (spec 015)
    │   ├── GetAdminDetail/GetAdminProductBySlugHandler.cs  # details by slug
    │   └── Commands/SetProductSiteVisibility/  # «Показувати на сайті» (spec 014)
    ├── Catalog.Infrastructure/Integrations/Excel/ClosedXmlProductExportWriter.cs  # export workbook
    └── Catalog.Domain/Products/Product.cs, Product.SiteVisibility.cs  # domain model, 1C flag and manual choice
```

## Structure diagram

```mermaid
flowchart LR
    A["GetAdminProductsEndpoint"] --> B["GetAdminProductListHandler"]
    A --> G["GetAdminProductBySlugHandler"]
    B --> D["ProductListProjection"]
    X["ExportAdminProductsEndpoint"] --> Y["ExportAdminProductsHandler"]
    Y --> D
    Y --> W["IProductExportWriter (ClosedXML)"]
    B --> H["ProductCategory"]
    G --> D
    G --> E["Product"]
    G --> H["ProductCategory"]
```

## Tests

[ApiContractTests.cs](../../../../tests/IntegrationTests/Platform/Api/ApiContractTests.cs) · [ProductSiteVisibilityApiTests.cs](../../../../tests/IntegrationTests/Catalog/SiteModels/ProductSiteVisibilityApiTests.cs) · [ProductSiteVisibilityTests.cs](../../../../tests/UnitTests/Catalog/Products/ProductSiteVisibilityTests.cs) · [ExportAdminProductsApiTests.cs](../../../../tests/IntegrationTests/Catalog/ProductExport/ExportAdminProductsApiTests.cs) · [ProductExportWriterTests.cs](../../../../tests/IntegrationTests/Catalog/ProductExport/ProductExportWriterTests.cs) · [ExportAdminProductsValidatorTests.cs](../../../../tests/UnitTests/Catalog/Products/ExportAdminProductsValidatorTests.cs) · [ProductMediaApiTests.cs](../../../../tests/IntegrationTests/Catalog/ProductMedia/ProductMediaApiTests.cs) (`withoutPhoto`, `hasStock`) · [CatalogStableUrlsApiTests.cs](../../../../tests/IntegrationTests/Catalog/Api/CatalogStableUrlsApiTests.cs)

Focused run: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~CatalogStableUrlsApiTests|FullyQualifiedName~ProductMediaApiTests|FullyQualifiedName~ProductExport"`.

## Related sources

[Contract](../../contracts/openapi.json) · [Product list SDD](../../specs/catalog/admin-product-list/README.md) · [Photo SDD (history, replaced by Media 001 stage 3)](../../specs/catalog/003-missing-product-photos/README.md) · [Product details SDD](../../specs/catalog/004-admin-product-detail/README.md) · [Stable URLs SDD](../../specs/catalog/005-stable-urls-and-category-content/README.md) · [Show on site by hand SDD](../../specs/catalog/014-manual-site-visibility/README.md) · [Excel export SDD](../../specs/catalog/015-product-excel-export/README.md).
