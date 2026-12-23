# 015 — Export products to Excel

**Module:** Catalog. **Status:** accepted 2026-12-23 (owner: «Да делаем так» to the concept pictures in the project). **Date:** 2026-12-23.

The owner wants to download the products of «Каталог → Товари» as an Excel table: all of them, one category, or any set of categories. The table holds only the ID, the name and three marks: on the site, new, on sale. No prices, no stock, nothing else.

## Quality targets

A rare staff action (a few a day) over about 2 330 products: one projection query and one workbook built in memory. The admin read target in [quality targets](../../../architecture/overview/quality-targets.md) (P95 1 s) applies; the public reads are not touched.

## Goal and boundaries

A person who may view «Товари» gets an `.xlsx` file with the chosen products.

**Out of scope:** prices, stock, categories or photos in the file; uploading the file back; exporting deleted products; the search and column filters of the list page (Excel has its own filter in the header row).

## Rules

- **PE-01. Columns.** Exactly five, in this order: «ID», «Назва» (the Ukrainian name the admin list shows), «На сайті», «Новинка», «Акція». A mark is the text «Так» or «Ні». The ID is a number cell; a name is always a text cell, so a name that starts with `=` is never a formula.
- **PE-02. «На сайті» is the result.** It is `ExportToSite` of the list projection: the manual «Показувати на сайті» wins over 1C ([spec 014](../014-manual-site-visibility/README.md) SV-02).
- **PE-03. Which products.** Without `categoryIds`: every product of the admin list. With them: the products of those categories and all their subcategories, each product once, also when a category and its subcategory are both given.
- **PE-04. Unknown category.** An ID that is not an active category answers 400 on `categoryIds` («Категорії вже немає…»), never a file that silently misses products.
- **PE-05. Order and look.** Rows by ID, as the list opens. The header row is bold, stays in place while scrolling, and has the Excel filter.
- **PE-06. An empty category** gives a file with the header row only.

**Rate limit.** Signed in, bulk export: `HeavyOperation` ([rate limit rules](../../../standards/rate-limit-rules.md)). **Idempotency.** A read; a repeat gives the same file. **Access.** The view permission of the products group, the same as the list that shows this data.

## API

| Operation | Method and path | Query | Answer |
| --- | --- | --- | --- |
| `exportAdminProducts` | `GET api/admin/products/export` | `categoryIds` (repeated, optional, up to 500) | 200 the `.xlsx` file; 400 wrong or unknown category; 403; 429 |

## Design

`GetAdminCategories` already returns `productCount` with subcategories, so the panel shows the number of products without a new endpoint. The workbook is built by ClosedXML in Infrastructure behind the port `IProductExportWriter`, as the other Excel files are. Alternative considered: build the file in the browser from `GET api/admin/products/all`; rejected, since it sends prices and stock the file must not hold and adds an Excel library to the admin bundle.

## File-role map

| Role | File |
| --- | --- |
| Query | `Catalog.Application/Features/Products/Queries/ExportAdminProducts/` (query, validator, handler) |
| Port | `Catalog.Application/Abstractions/Files/IProductExportWriter.cs`, `ProductExportRow.cs` |
| Shared tree | `Features/Categories/Shared/Tree/CategoryTreeIds.cs`: several selected categories |
| Excel | `Catalog.Infrastructure/Integrations/Excel/ClosedXmlProductExportWriter.cs` |
| Endpoint | `Catalog.Api/Endpoints/Products/ExportAdminProducts/ExportAdminProductsEndpoint.cs` |
| Tests | unit `tests/UnitTests/Catalog/Products/ExportAdminProductsValidatorTests.cs`; integration `tests/IntegrationTests/Catalog/ProductExport/` (HTTP, workbook) |

## Scenarios

- **SC-01 (PE-01, PE-03, PE-05).** No category → every product, five columns, by ID.
- **SC-02 (PE-03).** A category and one of its subcategories → the products of the whole branch, each once; other categories are absent.
- **SC-03 (PE-02).** 1C says no, the admin chose «Так» → «На сайті» is «Так».
- **SC-04 (PE-04).** An unknown category → 400; a zero or negative ID → 400.
- **SC-05 (PE-01).** A name that starts with `=` stays text.
- **SC-06.** Without sign-in 401; a role with the products section gets the file.

## Evidence

Unit `ExportAdminProductsValidatorTests` (4 cases) within all Catalog unit tests, 217/217. Integration `ProductExport` 13/13: access by role, every product by ID, a category branch once, the manual site choice, 400 for a wrong or unknown category, the workbook itself, and the query on PostgreSQL. Architecture tests 85/85 (folders, OpenAPI rules, rate limit coverage). `check_doc_links.py` and `check_module_maps.py` pass.

## Final audit (2026-12-23, backend-code-audit, scope: this change)

Quality targets read first: reads P95 328 ms against 1 s (2026-11-19), about 2 330 products. The workbook for 2 330 rows takes 0.2 s and 15 MB of allocations on a development machine, 1.2 s and 141 MB for ten times as many, on top of one projection query; the file is about 65 KB. With `HeavyOperation` (20 a minute) this stays inside the instance's 512 MiB.

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-01 | Low | `categoryIds` was `required` in the contract although every product is exported without it. | Fixed: nullable parameter. |
| AF-02 | Info | `CategoryTreeIds` handled one category, and calling it in a loop would read every category once per choice. | Fixed: one method for several categories, one read. |

Checked without findings: module boundaries (Catalog only, no new reference), CQRS (a query over the list projection, no aggregate), the file format behind an Application port, validation in Ukrainian, errors through `Result` and `ToProblem`, folder axiom, database (no tracking, one projection query, no loop), idempotency (a read), rate limit, access (the group of the list that shows the same data), no new ADR or C4 element.
