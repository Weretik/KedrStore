# Public site models

**Static code check:** 2026-12-25 (spec 007 stage 9, spec 010, spec 013, spec 016). **Module:** Catalog.

Anonymous reads the new public site is built from: model cards of a category with attribute filters, the search, the model page, the model address of an old product address, and the products of the Google Merchant feed. Decisions and scenarios are in [spec 007](../../specs/catalog/007-site-models/README.md) (M-04, M-09–M-12).

## Structure and relationships

[SiteModels endpoints](../../../../src/Modules/Catalog/Catalog.Api/Endpoints/SiteModels/SiteModelsEndpoints.cs) (route `api/catalog/{lang}`, anonymous) sends five queries. Each reads [PublicModelCatalog](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Shared/Public/PublicModelCatalog.cs) through [PublicModelCatalogReader](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Shared/Public/PublicModelCatalogReader.cs), which [PublicModelCatalogCache](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Shared/Public/PublicModelCatalogCache.cs) keeps for two minutes per process (an admin change reaches the site within that time): on-site products of public categories from the [list projection](../../../../src/Modules/Catalog/Catalog.Application/Features/Products/Shared/ProductListProjection.cs) (Cosmos and its subtree stay out), accepted models of public categories with all their exported products, whatever 1C category each has (spec 007 R-24), saved axes and texts, confirmed attribute values, the shared dictionary with swatch textures from the media library, and the category filters. An on-site product of a public category outside an accepted model becomes a model of its own under its product slug (M-04); an accepted model keeps its slug when the two collide.

- `GET {categorySlug}/models` and `GET models` — [list handler](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Queries/GetPublicSiteModels/GetPublicSiteModelsHandler.cs): models of the category tree (a former category slug still works) or of every category for the search. [PublicModelFilter](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Queries/GetPublicSiteModels/PublicModelFilter.cs) keeps a model when one of its products matches the attribute choices and the common filters; attribute filters only in a final category (400 in a parent, 404 for an unknown slug). [PublicModelFacets](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Queries/GetPublicSiteModels/PublicModelFacets.cs) counts models per value of the category's filters, applying every other choice. The search matches every word in the model name or in one product's names or 1C code; an exact on-site 1C code also gives `exactMatch`.
- `GET model/{modelSlug}` — [model handler](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Queries/GetPublicSiteModel/GetPublicSiteModelHandler.cs) and [PublicModelPageMapper](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Queries/GetPublicSiteModel/PublicModelPageMapper.cs): axes with the values the products have, each product with its axis values (`selection`), texts (Russian falls back to Ukrainian field by field; `descriptionHtml` is the sanitized formatted description, `description` its plain text), breadcrumbs, the shared characteristics, and the `documents` to download. A former model slug or the slug of a product inside an accepted model answers 404 with the address to redirect to.
- `GET product/{productSlug}/model` — [address handler](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Queries/GetPublicProductModelAddress/GetPublicProductModelAddressHandler.cs): the model and axis values of a current or former product slug (M-11); a product off the site or deleted gives 404 with its category as [CatalogRedirect](../../../../src/Modules/Catalog/Catalog.Contracts/Category/CatalogRedirect.cs).
- `GET merchant-feed` — [feed handler](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Queries/GetPublicMerchantFeed/GetPublicMerchantFeedHandler.cs) and [MerchantFeedItems](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Queries/GetPublicMerchantFeed/MerchantFeedItems.cs) ([spec 013](../../specs/catalog/013-merchant-feed/README.md)): every on-site product with a retail price and a photo outside categories closed from search, ordered by 1C code, with the model text the admin wrote (search, short, then the plain text of the full description; empty when none), its model slug and `selection`, `groupId` for a model of several products, the category path, and the 1C manufacturer as `brand`. Policy `HeavyOperation`: the whole catalogue in one answer; the site builds `feeds/google-merchant.xml` from it.

For search engines ([spec catalog/011](../../specs/catalog/011-site-search-settings/README.md)): the model page carries `isClosedFromSearch` from its category («Закрити від пошуку»), and a model card carries `updatedAt`, the latest change of the accepted model, its texts and its [documents](model-documents.md) (`null` for a product of its own), which the site's sitemap uses as `lastmod`.

Model descriptions are formatted. The admin save ([handler](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Commands/SetSiteModelText/SetSiteModelTextHandler.cs)) runs the HTML through [SiteModelDescriptionCleaner](../../../../src/Modules/Catalog/Catalog.Infrastructure/Integrations/Html/SiteModelDescriptionCleaner.cs) (allow-list, picture addresses from the media library by file id) and stores the HTML with its plain text as [ProductGroupDescription](../../../../src/Modules/Catalog/Catalog.Domain/Groups/Texts/ProductGroupDescription.cs). When a library file is replaced or deleted, [SiteModelDescriptionPictures](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModels/Shared/SiteModelDescriptionPictures.cs) updates the descriptions that show it.

The product endpoints of [public products](public-products.md) stay for the current Angular site until the Next.js site moves to models (stage 6).

## Code structure

```text
src/Modules/Catalog/
├── Catalog.Api/Endpoints/SiteModels/  # public group: five anonymous GET routes
├── Catalog.Contracts/SiteModels/Public/              # request, list, page and merchant feed DTOs
└── Catalog.Application/Features/SiteModels/Public/
    ├── Common/      # PublicModelCatalog (+ reader, facts records), PublicModelPageMapper
    ├── GetList/     # query, validator, handler, PublicModelFilter, PublicModelFacets
    ├── Get/         # model page query and handler
    ├── GetProductAddress/   # old product address → model
    └── GetPublicMerchantFeed/  # Google Merchant feed items (spec 013)
```

## Structure diagram

```mermaid
flowchart LR
    A["Public site model endpoints"] --> B["GetPublicSiteModelsHandler"]
    A --> C["GetPublicSiteModelHandler"]
    A --> D["GetPublicProductModelAddressHandler"]
    A --> J["GetPublicMerchantFeedHandler"]
    J --> E
    B --> E["PublicModelCatalogReader"]
    C --> E
    D --> E
    B --> F["PublicModelFilter / PublicModelFacets"]
    C --> G["PublicModelPageMapper"]
    E --> H["IReadCatalogDbContext"]
    E --> I["IProductMediaLibrary"]
    E --> K["IModelDocumentFiles"]
```

## Tests

[PublicSiteModelTests.cs](../../../../tests/IntegrationTests/Catalog/SiteModels/PublicSiteModelTests.cs) · [PublicSiteModelPostgresTests.cs](../../../../tests/IntegrationTests/Catalog/SiteModels/PublicSiteModelPostgresTests.cs) (real PostgreSQL) · [PublicSiteModelsApiTests.cs](../../../../tests/IntegrationTests/Catalog/Api/PublicSiteModelsApiTests.cs) (includes the merchant feed) · [MerchantFeedItemsTests.cs](../../../../tests/UnitTests/Catalog/Groups/MerchantFeedItemsTests.cs) · [ApiContractTests.cs](../../../../tests/IntegrationTests/Platform/Api/ApiContractTests.cs)

[Descriptions](../../../../tests/IntegrationTests/Catalog/SiteModels/Descriptions/) (cleaner, media changes, migration of plain texts; filter `SiteModelDescription`)

Focused run: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~PublicSiteModel"`.

## Related sources

[Contract](../../contracts/openapi.json) · [Catalog attributes and admin models](attributes.md) · [Spec 007](../../specs/catalog/007-site-models/README.md).
