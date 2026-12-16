# Feature audit: Reports — sales analysis (reports/001)

- **Date:** 2026-12-16, after implementation, by skill `backend-code-audit`.
- **Scope:** `src/Modules/Reports/*`, `Catalog.Contracts/Names` + `Catalog.Infrastructure/Contracts/Names`, `Sales.Contracts/Names` + `Sales.Infrastructure/Customers/CounterpartyNames.cs`, host composition, Dockerfiles, migration `InitialReports`.
- **Method:** static review of every file; `dotnet test` of `UnitTests.Reports` (49), `IntegrationTests.Reports` (7), `ArchitectureTests` (82, including folder axiom, module isolation, OpenAPI and rate-limit rules); `check_module_maps.py`, `check_doc_links.py`. No PostgreSQL run: the integration host is in-memory, so SQL plans and trigram indexes are not measured.

## Step 0: quality targets

[Quality targets](../../../../architecture/overview/quality-targets.md): reads P95 ≤ 1 s (measured 328 ms), writes P95 ≤ 2 s (1 159 ms). Expected load: one administrator, a few uploads a month, rare reads. Data volume: about 1–3 thousand lines a month, under 40 thousand lines a year. The deviation report reads at most 13 months grouped in SQL (product × month × currency) and compares in memory; the by-month report pages in SQL. No measured P95 yet for these endpoints: measure after the six months are loaded (Cloud Run latency of `GET /api/admin/reports/sales/*`).

## Checks

| Area | Result |
| --- | --- |
| Module and data | New module `Reports`, own schema `reports`, own `DbContext` and migration history; no FK or navigation to Catalog or Sales; links keep the target code and a name snapshot. |
| Cross-module | Only `Catalog.Contracts` (`ICatalogProductNames`) and `Sales.Contracts` (`ICounterpartyNames`), read through adapters in `Reports.Infrastructure/Adapters`. |
| Layers | Handlers order steps; rules in `SalesMonth` (replace only its own month, merge duplicates), `NameLink` (manual wins), `ReportPeriod`, `ReportName`; endpoints map request → command and the result through the one mapper. |
| DDD | Roots `SalesMonth`, `NameLink` marked; `SalesLine` changed only through the root; typed ids; value objects `ReportName`, `ReportPeriod`, `LinkTarget` with `Create` returning a result. |
| Validation and errors | FluentValidation for every input with Ukrainian messages; file errors as `errors.file`; no exceptions for business rules. |
| Database | Reads `AsNoTracking` with projections; one `SaveChanges` per command; search by words with `LIKE` on lower-case key columns backed by `gin_trgm_ops`; indexes `(Month, ProductKey)`, `(BuyerKey, Month)`, unique `(Month)`, `(Kind, NameKey)`. |
| Folder axiom | Architecture test passes; largest folder 6 files. |
| Rate limits | Upload `Upload`; by-month and deviations `HeavyOperation`; the rest under the global limit. |
| Access | `RequireAdminRole` on the group; tests cover 401, 403 (manager) and 200 (admin). |

## Findings

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-001 | Medium | `AutoLinker.Match` compared the full key only, while the 1C report adds a unit «(шт.)» to product names; most products would stay unlinked. | Fixed and verified: `ReportName.WithoutUnit` and a second pass in `AutoLinker` (`AutoLinkerTests`, 3 new cases). |
| AF-002 | Low | Two uploads of one month, or a link racing an automatic link, ended in an unhandled save error (500) instead of the idempotency rules' caught violation. | Fixed and verified: both handlers answer 409 with a Ukrainian message; endpoints declare 409; idempotency table row added. |
| AF-003 | Low | Buyers link only to clients the admin has; the 1C client sync skips clients without an e-mail, so many buyers will stay unlinked. | Addressed 2026-12-16 by R-10: such a buyer can be marked «Немає на сайті — 1С не передає» and links itself when the client appears (`NameLinkTests`, `ReportsApiTests.BuyerMissingFromAdmin_…`); fixing the sync stays a separate decision. |
| AF-004 | Info | P95 of the two heavy reads is not measured yet. | Open, non-blocking: measure after loading six months (see Step 0). |

| AF-005 | Medium | Change 2026-12-16 (all tabs in one file): the ClosedXML workbook held the whole year in memory (peak about 435 MB of process memory for 125 000 rows), close to a 512 MiB Cloud Run instance. | Fixed and verified: streaming `OpenXmlSalesReportReader`; the full 12-tab upload passes with the .NET heap capped at 256 MB (SDD «Size and memory»). |
| AF-006 | Low | Change 2026-12-16: a nullable target on `NameLinks` could leave a row with neither a target nor the mark. | Fixed and verified: check constraint `CK_NameLinks_TargetOrMark`; the domain sets the target and the mark only together; reads of product codes skip rows without a target. |

Re-audit 2026-12-16 of the change (upload of all tabs, R-10 mark): the new command has one use case folder (command, handler, validator), the rule lives in `NameLink` (`CreateNotInAdmin`, `MarkNotInAdmin`, `LinkFoundClient`), one `SaveChanges` per command, a repeat is a no-op, the endpoint is a cheap signed-in write under the global limit, the migration only widens columns and adds a defaulted column and a check (the previous release keeps working until a mark is made), the folder axiom test passes.

| AF-007 | Medium | Change 2026-12-16 (year file): the owner's December tab has a product row with «.» as quantity and turnover (no sale); the strict parser refused the whole file for it. | Fixed and verified: such a row is no sale; an unreadable row is skipped and reported with its tab and row (`SalesReportParserTests`, `ReportsApiTests.UploadKey_…`). |
| AF-008 | Info | Change 2026-12-16 (R-12): an anonymous upload endpoint. | Addressed: only the active key passes (hash lookup, unique index, no key stored), rate limit `Upload`, the key can only upload, 401 for every wrong key (no 400 that tells keys apart), revoke in the admin; documented in endpoint access. A second `SaveChanges` records the last use before the upload's own save: a failed upload still counts as a use, accepted. |

Re-audit 2026-12-16 of the change (R-2 empty rows, R-11 month totals, R-12 upload key): one use case per folder, rules in `UploadKey` (`Create`, `Revoke`, `MarkUsed`), the hash in the `UploadKeySecret` value object, month totals summed in SQL with the same filters, migration adds a table only, folder axiom and validator coverage tests pass.

No open finding blocks delivery.
