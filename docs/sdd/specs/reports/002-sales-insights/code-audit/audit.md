# Feature audit: Reports — sales insights over two years (reports/002)

- **Date:** 2026-12-17, final audit after implementation by two parallel agents, their merge and the unification of the shared helpers, by skill `backend-code-audit`.
- **Scope:** `src/Modules/Reports/Reports.Application/Features/Insights/**`, `src/Modules/Reports/Reports.Api/Endpoints/Insights/**`, `Reports.Api/Endpoints/QueryEnum.cs`, registration in `ReportsModule`, `tests/UnitTests/Reports/Application/{Insights/*,ReportsValidatorTests.cs}`, `tests/IntegrationTests/Reports/ReportsInsights*.cs`, the spec, the feature cards, the system, module and feature maps, rate limit and database rules, `docs/sdd/contracts/openapi.json`.
- **Method:** static review of every file; `dotnet test` of `UnitTests` Reports (139) and the whole unit project (869), `IntegrationTests.Reports` (28), `ArchitectureTests` (84, including the folder axiom, module isolation, validator coverage, OpenAPI and rate-limit rules); `dotnet build` of `Host.Api` regenerated `openapi.json` with no difference; `check_doc_links.py`, `check_module_maps.py`. The Reports integration host uses the EF in-memory provider, so the PostgreSQL translation and plans of the grouped reads are not measured (AF-010).

## Step 0: quality targets

[Quality targets](../../../../architecture/overview/quality-targets.md): reads P95 ≤ 1 s (confirmed, measured 328 ms overall), P99 ≤ 3 s (proposed, 882 ms). There is no row for heavy admin report reads; the spec proposes P95 under 2 s for two stored years (to confirm with the owner, AF-009). Expected load: one or two people in the Admin «Звіти», a few reads a day, rate limit `HeavyOperation` (20 a minute). Data volume: about 125 000 lines a year, two years stored; each query reads one short row per stored month, at most two grouped reads (one row per key and month, about 2 × 12 × a few thousand rows) and short `NameLinks` reads by key. No current value for these endpoints: measure the Cloud Run latency of `GET /api/admin/reports/sales/*` after deploy. No speed verdict is given without it.

## Checks

| Area | Result |
| --- | --- |
| Module and data | Read-only feature of the existing `Reports` module over its own `reports.SalesMonths`, `SalesLines`, `NameLinks`; no table, migration or cross-module call. |
| Layers, CQRS | Level 1: five queries, each in its own `Queries/<UseCase>/` folder (query, handler, validator, calculator, DTO); handlers only read and hand grouped rows to pure calculators; no aggregate is loaded, no `SaveChanges`. Endpoints map query parameters to the query and the `Result` through `ToHttpResult`. |
| Shared rules | `Insights/Shared` (6 files) is used by every query: `SalesPeriod` (I-1, I-2, the one read of the stored months), `SalesPeriodValidator`, `InsightPaging` + `InsightPageValidator`, `KeyMonthSum` (+ the grouped read), `InsightNames` (codes, search, latest name), `InsightPercent` (I-7). No `TODO(merge)` remains. |
| Validation and errors | FluentValidation for every input with Ukrainian messages; period and page rules included from the shared validators; 404 through `Result.NotFound` with a Ukrainian message; no exception for a rule. |
| Database | `AsNoTracking` everywhere; grouping and sums in SQL; dollars filtered before grouping; no query in a loop; search and paging in memory over grouped rows (accepted, AF-007). Filters use the existing `(Month, ProductKey)` and `(BuyerKey, Month)` indexes. |
| Folder axiom | Largest folders hold 6 files (`Insights/Shared`, `tests/UnitTests/Reports/Application/Insights`); architecture test passes. |
| Rate limits | `HeavyOperation` on all five (`RateLimitCoverageTests` pass); listed in the rate limit rules. |
| Idempotency | Read-only: a repeat reads the same figures; no key, no table row. |
| Access | Group `/api/admin/reports/sales`, permission `reports.sales` (roles table row `/api/admin/reports/**`); tests cover 401, 403 (manager) and 200 for every endpoint. |
| Contract | Operation ids, summaries, `Produces<T>`, `ProducesProblem`; `openapi.json` unchanged by the unification. |
| Architecture records | No new module, host, external system or way to run work: no ADR or C4 change needed. |

## Findings

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-001 | Medium | After the merge, ABC, seasonality and suggestions carried their own copies of the shared rules (`AbcPeriod`, `AbcSum`, `SeasonalSum`, `BuyerMonthSum`, private `Matches`, private code reads, private page-size constants and validators), marked `TODO(merge)`. | Fixed and verified: all five queries use `Insights/Shared`; `AbcPeriod.cs` and the copies are deleted; HTTP shapes and parameters unchanged (`openapi.json` identical after the build). |
| AF-002 | Medium | `AbcPeriod` scaled every partly stored base month to a whole month, while I-2 and year over year scale only the base of a running last month; ABC's `lastYearTurnover` and year over year's base could differ for the same months. | Fixed and verified: ABC uses `SalesPeriod.ScaleBase` (`AbcCalculatorTests.RunningMonth_…`). A difference shows only for a past month stored partly. |
| AF-003 | Low | Percents were rounded differently: ABC shares to two decimals, year over year and buyer flow to one. | Fixed and verified: I-7 in the spec, `InsightPercent` (0–100, one decimal), `InsightsSharedTests.Percents_…`, ABC tests updated; types unchanged. |
| AF-004 | Low | The ABC, seasonality and suggestions agent described R-19–R-21 in the sales-analysis card; the sales-insights card covered only R-17 and R-18; the feature, module and system maps named only the first two insights; the rate limit rules did not list the overview and the insights. | Fixed: lines moved to [sales-insights.md](../../../../features/reports/sales-insights.md), maps and rate limit rules updated; doc checks pass. |
| AF-005 | Low | The spec's Design table named `GetSeasonality/` (the code has `GetSalesSeasonality/`) and missed `AbcClass`, `BuyerProductTotal` and the shared loaders; the Tests section did not name the second integration file; R-21 said «÷ 12» while the code divides by the window's months (fewer than 12 when less is stored). | Fixed: Design, Tests, R-21 and the performance note match the code. |
| AF-006 | Low | Folder axiom: `tests/UnitTests/Reports/Application/Insights` held 7 files. | Fixed and verified: the ABC, seasonality and suggestions validator cases moved into `ReportsValidatorTests` (as the spec says), 6 files remain; architecture test passes. |
| AF-007 | Info | Database rules 1.4 and 2.1 ask to search and page in SQL; the insights search and page in C# over the grouped rows. | Accepted by design and recorded in the database rules' known deviations: the totals, summaries and top lists need every grouped row, the code searched comes from `NameLinks`, and the rows are one per product or buyer (a few thousand). |
| AF-008 | Low | The insights endpoints (and the 001 overview) parsed enum query values through `DeviationsEndpoints.Parse`, a dependency of one endpoint feature on another; suggestions read the buyer's name in a separate query and two records named `BuyerProductSum` with different fields lived in two use cases. | Fixed and verified: `Reports.Api/Endpoints/QueryEnum.cs` serves every Reports endpoint; the buyer's name comes with its grouped read (the name of its newest month, as I-3 rows); the suggestions record is `BuyerProductTotal`. |
| AF-009 | Info | Quality targets have no row for heavy admin report reads; the spec's 2 s target is proposed and not measured. | Open, non-blocking: the owner confirms the number; measure after deploy (Step 0). |
| AF-010 | Info | The Reports integration tests run on the EF in-memory provider, so the PostgreSQL translation of the grouped reads (`GroupBy` with `Max`/`Sum`, `Contains` over months) is checked only by the same shapes already used by reports/001. | Open, non-blocking: watch the first production reads; a Testcontainers run of the Reports API tests would close it. |

No open finding blocks delivery.
