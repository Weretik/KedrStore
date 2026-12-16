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

| AF-009 | High | Production 2026-12-16 (year file in the admin): «Сервер недоступний». The upload read, saved and linked about 125 000 lines in the request, in one transaction to the database outside Google Cloud; it ran out of the 512 MiB instance or past Cloudflare's ~100 s, and the browser got no CORS headers. Logs were not read (no Google Cloud access in the agent's environment); the cause is inferred from the code and the size. | Fixed and verified: R-13. The request only stores the file and the outbox message (one save) and answers 202; the task `reports-sales-uploads` in the Cloud Run Job saves month by month and clears the tracker (`ReportsApiTests`, `SalesUploadQueueTests`). |
| AF-010 | Low | Change R-13: two runs of the task at once could take the same upload; `Start` has no concurrency token. | Accepted: Scheduling runs a task once at a time (claim with `Version`), and a run is freed only after `MaxMinutes` 60, far above the year's processing (about 1 minute per year of data in the job). Add a row version if the task is ever run in parallel. |
| AF-011 | Info | Change R-13: the processing saves once per month, so a failure halfway leaves the earlier months stored. | Accepted by the owner's wish that a failed month does not undo the others; the upload's reason names the months already stored, and uploading the file again replaces them. |

Re-audit 2026-12-16 of the change (R-13 upload queue): Step 0: the admin upload must answer in under 2 s for the 20 MB limit (proposed; the request now only copies the file), and a year is processed within 5 minutes of the upload (proposed: one tick, the job start and about a minute of work); neither is measured in production yet. `SalesUpload` is a root with its rules (`Start`, `Interrupt` with 3 attempts, `Complete`, `Fail`), a Guid v7 id (public to the script) and a value-object result stored as `jsonb`; one use case per folder; the command makes one `SaveChanges` with its outbox message; reads project without the file; the cross-module call goes only through `Scheduling.Contracts` from an outbox handler; the new indexes cover the queue and the list; the migration adds two tables only (the previous release keeps working); rate limits `Upload` and `PublicRead` on the anonymous key endpoints; folder axiom, validator and rate-limit coverage tests pass; C4, module map, data model, idempotency table and endpoint access updated.

No open finding blocks delivery.

Re-audit 2026-12-16 of the change (R-12 removed, owner: only the admin button uploads): the `UploadKeys` aggregate, its four use cases, the admin key endpoints and the two anonymous endpoints (`POST /api/reports/sales/months`, `GET /api/reports/sales/uploads/{id}`) are deleted with their tests; `SalesUpload` has no source, `QueueSalesUploadCommand` takes only the file, `SalesUploadDto` has no `source`. Database: migration `ReportsRemoveUploadKeys` drops `reports.UploadKeys` (read only by the removed key endpoints, so the previous release loses only those during the deploy minutes) and makes `SalesUploads.Source` nullable with default `Admin` (a shadow property) so the previous release still reads and writes it; dropping the column is the contract step of the next change (database rules 5.2). AF-008 is closed: no anonymous endpoint remains. Folders: architecture tests pass (84). Rate limits, idempotency and roles tables updated. No new findings.

Re-audit 2026-12-16 of the change (R-14 overview, R-15 buyers and last year, R-16 one row by month; concept A chosen by the owner): Step 0: the overview and the deviation reports are read on demand by one or two people; target P95 under 1.5 s for a year of about 125 000 lines (proposed, to confirm by the request log after deploy); the overview makes 5 reads (stored months, month totals grouped in SQL, product and buyer sums of at most 14 months grouped in SQL, codes), the item 3; nothing is loaded line by line. CQRS level 1: queries project straight to DTOs, no aggregate is touched. The rules live in pure `DeviationRules` and `OverviewCalculator` with unit tests. Shared month selection moved to `Features/Comparison` (the folder test forbids one use case using another). Folders hold at most 6 files; architecture tests pass (84). Rate limits: the two new reads use `HeavyOperation` (`RateLimitCoverageTests` pass). No writes, so no idempotency change. No new findings.
