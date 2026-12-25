# 016 — Documents of a site model

**Module:** Catalog (files in Media). **Status:** accepted 2026-12-25 (owner chose variant 3 and accepted the pictures: «Ладно, оставляй как есть»). **Date:** 2026-12-25.

A customer wants files (instructions, certificates) shown under a product in the public catalogue. Staff attach PDF files to a **model**, name them and order them in the admin; a visitor sees them on the model page and downloads them. A model without files shows nothing.

## Quality targets

Reads and writes keep the targets in [quality targets](../../../architecture/overview/quality-targets.md) (reads P95 1 s, writes P95 2 s). Expected volume: a few documents for some of the models, a few uploads a week. The public model catalogue gets two more queries per two-minute load. An upload of up to 20 MB goes through the API to the CDN over FTP and may take longer than 2 s; it is rare and staff-only.

## Goal and boundaries

- **Given** a model with two PDF files, **when** a visitor opens its page, **then** the page lists both with their titles and sizes and downloads them.
- **Out of scope:** other formats; documents of a single product or category; private documents; picking a document from «Медіатека»; the mobile app.
- **Public files.** Everything attached here is open to anyone. Waybills and invoices with customer data must not be uploaded; the admin says so next to the button.

## Rules

- **R-01. Owner.** Documents belong to an accepted model. A proposed model answers 409, because automation may still remove it and its files would stay without an owner. Accepted models are never deleted.
- **R-02. Format.** PDF only, checked by content (`%PDF-`), 1 byte to 20 MB.
- **R-03. Title.** Ukrainian is required, Russian is optional, up to 150 characters each. The public API gives the Ukrainian title when Russian is empty.
- **R-04. One save.** The admin sends the whole list in site order. A document left out is removed, one without an ID is added, a changed `fileId` replaces the file and keeps the document's ID. The same list changes nothing.
- **R-05. Limits.** Up to 10 documents per model. A file belongs to one document; it can neither repeat nor move to another document.
- **R-06. Two steps.** A PDF is uploaded first and answers a `fileId`; nothing on the site changes until the save names it. A file uploaded and never saved stays on the CDN unused (a small storage cost).
- **R-07. Files after the save.** Files that no document names any more are deleted from the CDN and from Media after the save. A CDN failure is logged with the file IDs and does not fail the save.
- **R-08. Not pictures.** «Медіатека» neither lists, counts, renames, moves nor deletes these files, and the CDN sync does not register them.
- **R-09. Public page.** `GET api/catalog/{lang}/model/{slug}` carries `documents` (id, title, size, url) in order; a document whose file is missing is left out. A change of the list moves the model's `updatedAt` for the sitemap. The site sees a change within the two-minute catalogue cache plus its own cache.

## API

| Operation | Method and path | Body | Answer |
| --- | --- | --- | --- |
| `getAdminSiteModelDocuments` | `GET api/admin/site-models/{id}/documents` | — | 200 `SiteModelDocumentsDto` (`version`, `items`); 404 |
| `setAdminSiteModelDocuments` | `PUT api/admin/site-models/{id}/documents` | `version`, `items` (`id`, `fileId`, `titleUk`, `titleRu`) | 200 `SiteModelDocumentsDto`; 400; 404; 409 changed by someone else, or a proposed model |
| `uploadAdminSiteModelDocumentFile` | `POST api/admin/site-models/document-files` | multipart `file` | 200 `SiteModelDocumentFileDto`; 400 not a PDF; 413; 503 without the CDN |

Access: the same permissions as the other `api/admin/site-models` operations (`catalog.showcase`, `catalog.products`, `catalog.categories`; view or edit by the HTTP method).

**Rate limit.** Upload: policy `Upload`. The read and the save are cheap signed-in calls under the global soft limit.

**Idempotency.** The save sends the target state: a repeat with the current version changes nothing; a repeat of a save that already added a document answers 409 (its version is old), and the admin reloads. A repeated upload stores a second unused file. Deleting files twice does nothing.

**Concurrency.** `version` is PostgreSQL `xmin` of the list row; an older one answers 409. Two first saves at once meet at the primary key, two documents taking one file at the unique `FileId` index; the loser answers 409.

## Data

Schema `catalog`, additive migration `20261225181525_ProductGroupDocuments`; the previous release ignores both tables. Rollback drops them; the PDF files stay in Media. Release order: this backend first, then kedr-web. The site reads a missing `documents` field as no files, so either side can be rolled back alone.

- `CatalogProductGroupDocumentLists`: `GroupId` (PK, FK to the model, cascade), `UpdatedAt`, `xmin`.
- `CatalogProductGroupDocuments`: `Id` (int identity), `GroupId` (FK to the list, cascade), `FileId` (Media file ID, no FK across modules, unique), `TitleUk`, `TitleRu`, `Position`; index on `GroupId`.

## Decisions

- **A root of its own.** `ProductGroupDocumentList` is a separate aggregate, not a part of `ProductGroup`: a concurrency token on the model would make the 1C sync compete with the admin form.
- **PDF in Media, apart from pictures.** The file is a `MediaFile` row with content type `application/pdf` under `model-documents/`; other modules reach it through `IMediaDocumentStore`. No second storage, no new module, so no ADR ([ADR-0011](../../../architecture/decisions/0011-media-library-on-cdn.md) is extended by one line).

## File-role map

| Role | File |
| --- | --- |
| Domain | `Catalog.Domain/Groups/Documents/` (list root, document, title value object, entry, ID) |
| Contract | `Catalog.Contracts/SiteModels/SiteModelDocumentDtos.cs`; `Public/PublicSiteModelDtos.cs` gets `documents` |
| Use cases | `Features/SiteModelDocuments/` (`Commands/SetSiteModelDocuments`, `Commands/UploadSiteModelDocumentFile`, `Queries/GetSiteModelDocuments`, `Shared` reader) |
| File port | `Abstractions/Media/IModelDocumentFiles.cs`, adapter `Catalog.Infrastructure/Adapters/Media/ModelDocumentFiles.cs` |
| Data | `Persistence/Groups/Documents/` (configurations, list store), migration `ProductGroupDocuments` |
| Endpoints | `Catalog.Api/Endpoints/SiteModelDocuments/` |
| Media | `Media.Contracts/Files/IMediaDocumentStore.cs`, `Media.Infrastructure/Contracts/Files/MediaDocumentStore.cs`; picture reads and specs skip `application/pdf` |
| Public read | `Features/SiteModels/Shared/Public/` (facts, catalogue, reader), `PublicModelPageMapper` |

## Scenarios

- **SC-01 (R-02, R-06, R-08, R-09).** Upload, save, open the public page: the document is there with its title and size, and not in «Медіатека».
- **SC-02 (R-03–R-05, R-07).** Add two, rename one, swap the order, replace a file (the ID stays, the old file is gone), remove all.
- **SC-03 (R-01, R-02, R-05).** Not a PDF, an empty file, an unknown file, a file of another model, a proposed model, no CDN: refused.
- **SC-04 (concurrency).** A save over a newer version, a save from an empty form, two first saves at once: 409, the files stay.

## Evidence

- Unit: `tests/UnitTests/Catalog/Groups/ProductGroupDocumentListTests.cs`.
- Integration: `tests/IntegrationTests/Catalog/SiteModels/Documents/` (HTTP with access per role; PostgreSQL), `MediaPostgresTests.DocumentStore_KeepsPdfsOfItsDirectory_AndDeletesOnlyThem`.
- Run on 2026-12-25: all Catalog integration tests with PostgreSQL, the OpenAPI and contract tests (224), unit tests of `Catalog.Groups` and `Media` (44), architecture tests (85), documentation links and maps.

## Final audit (2026-12-25, backend-code-audit, scope: this change)

[Quality targets](../../../architecture/overview/quality-targets.md) read first: reads P95 328 ms against 1 s, writes P95 1 159 ms against 2 s. The public read gains two indexed queries per two-minute load; the new writes are rare and staff-only.

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-01 | Medium | A picture field of another module (product photo, article cover) could take the ID of a PDF, because the by-ID contracts of Media returned every file. | Fixed: `IMediaFileLookup` and `IMediaFileDirectory` skip `application/pdf`; covered by the document store test. |
| AF-02 | Medium | Two first saves at once, or two documents taking one file, would end in an unhandled unique violation (500). | Fixed: `ProductGroupDocumentListStore` turns it into 409; test `TwoFirstSavesAtOnce_OneWins_TheOtherAnswersConflict_SC04`. |
| AF-03 | Low | The save makes two commits: the list in Catalog, then the deleted files in Media. If the second fails, a removed PDF stays reachable by its direct address. | Accepted, as for replaced pictures: the error log names the file IDs, their rows stay in Media, and deleting again is safe. |
| AF-04 | Low | An uploaded file that is never saved stays on the CDN. | Accepted: the same storage-only cost as other uploads (idempotency rules). |

Checked without findings: module boundaries (Catalog reaches Media only through `Media.Contracts`), aggregate and value object rules, CQRS level 1, validation in Ukrainian, folder axiom, additive migration, permissions with a test per role, rate limit, OpenAPI rules, no new personal data, no new cost.
