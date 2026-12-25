# Documents of a site model

**Static code check:** 2026-12-25. **Module:** Catalog (files in Media).

PDF files (instructions, certificates) staff attach to an accepted model; visitors download them on the model page. Rules, scenarios and decisions are in [spec 016](../../specs/catalog/016-model-documents/README.md).

## Structure and relationships

[SiteModelDocuments endpoints](../../../../src/Modules/Catalog/Catalog.Api/Endpoints/SiteModelDocuments/SiteModelDocumentsEndpoints.cs) (`api/admin/site-models`) upload a PDF, read a model's documents and save the whole list. The [save handler](../../../../src/Modules/Catalog/Catalog.Application/Features/SiteModelDocuments/Commands/SetSiteModelDocuments/SetSiteModelDocumentsHandler.cs) changes the aggregate [ProductGroupDocumentList](../../../../src/Modules/Catalog/Catalog.Domain/Groups/Documents/ProductGroupDocumentList.cs) (up to 10 documents, `xmin` version, 409 for an older one) and then deletes the files nobody names. Titles are the value object [ProductGroupDocumentTitle](../../../../src/Modules/Catalog/Catalog.Domain/Groups/Documents/ProductGroupDocumentTitle.cs).

Files go through the port [IModelDocumentFiles](../../../../src/Modules/Catalog/Catalog.Application/Abstractions/Media/IModelDocumentFiles.cs) to [IMediaDocumentStore](../../../../src/Modules/Media/Media.Contracts/Files/IMediaDocumentStore.cs): CDN directory `model-documents/`, checked by content, hidden from «Медіатека». The public model page ([public site models](public-site-models.md)) carries them as `documents`.

## Code structure

```text
src/Modules/Catalog/
├── Catalog.Api/Endpoints/SiteModelDocuments/             # read, save, upload
├── Catalog.Application/Features/SiteModelDocuments/
│   ├── Commands/{SetSiteModelDocuments,UploadSiteModelDocumentFile}/
│   ├── Queries/GetSiteModelDocuments/
│   └── Shared/SiteModelDocumentsReader.cs                # documents with their files, for the admin
├── Catalog.Domain/Groups/Documents/                      # list (root), document, title, entry, ID
└── Catalog.Infrastructure/
    ├── Adapters/Media/ModelDocumentFiles.cs
    └── Persistence/Groups/Documents/                     # configurations, list store
```

## Structure diagram

```mermaid
flowchart LR
    A["SiteModelDocuments endpoints"] --> B["SetSiteModelDocumentsHandler"]
    A --> C["UploadSiteModelDocumentFileHandler"]
    B --> D["ProductGroupDocumentList"]
    D --> E[("schema catalog")]
    B --> F["IModelDocumentFiles"]
    C --> F
    F --> G["Media: IMediaDocumentStore"]
    G --> H["CDN model-documents/"]
    P["PublicModelCatalogReader"] --> E
    P --> F
```

## Tests

[Domain rules](../../../../tests/UnitTests/Catalog/Groups/ProductGroupDocumentListTests.cs) · [HTTP and PostgreSQL](../../../../tests/IntegrationTests/Catalog/SiteModels/Documents/) · [Media store](../../../../tests/IntegrationTests/Media/MediaPostgresTests.cs)

Focused run: `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~SiteModelDocuments"`; unit filter `FullyQualifiedName~ProductGroupDocumentList`.

## Related sources

[Contract](../../contracts/openapi.json) · [Media library](../media/media-library.md) · [Database map](../../architecture/data-model/catalog-products.md).
