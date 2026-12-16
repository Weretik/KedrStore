# 014 — Show a product on the site by hand

**Module:** Catalog. **Status:** accepted 2026-12-14 (owner: «да делай» to the plan in the thread «Добавить ручной показ товара на сайте»). **Date:** 2026-12-14.

1C sends every product with «выгружать на сайт» (`ExportToSite`), and the site shows only such products. The owner wants an own mark in the admin that wins over 1C: by default it follows 1C; «Так» shows the product even when 1C says no; «Ні» hides it even when 1C says yes. The 1C sync never overwrites it, and «Як в 1С» brings the 1C value back. Site models follow the result (owner, 2026-12-14: «и в моделях ето ж учитывалось»). This follows the project rule that changes made in the admin win over 1C.

## Quality targets

Admin-only, rare writes (a few products a day). The public reads keep their targets in [quality targets](../../../architecture/overview/quality-targets.md): they keep reading one boolean column, so no read changes shape.

## Goal and boundaries

A person who may manage the site catalog chooses «Як в 1С», «Так» or «Ні» for one product; the site, its models, the sitemap, the Google Merchant feed and every admin count use the result.

**Out of scope:** changing many products at once; writing the mark to 1C; a separate mark per language; the mobile app (it does not use the mark).

## Rules

- **SV-01. Three values.** `Product.SiteVisibility` is `AsOneC` (default), `Shown` or `Hidden` (domain enum `ProductSiteVisibility`).
- **SV-02. Two stored facts, one result.** `Product.ExportToSiteOneC` keeps what 1C sent. `Product.ExportToSite` stays the result that every reader uses: `Shown` → true, `Hidden` → false, `AsOneC` → `ExportToSiteOneC`. Only the aggregate root computes it, so the two can never disagree.
- **SV-03. 1C never overwrites the choice.** `Product.UpdateFromOneC` and `Product.Create` write only `ExportToSiteOneC` and recompute the result; `SiteVisibility` is never touched by the sync.
- **SV-04. Change.** `Product.SetSiteVisibility(visibility, now)` sets the choice and recomputes the result; it answers whether anything changed, and `UpdatedAt` moves only then. A deleted product answers 404, as for other admin product changes.
- **SV-05. Effect right away.** After a change the product list projection and the site models are rebuilt in the same request (as after a manual attribute), and the site models cache is dropped, so the admin shows the result at once. The public model catalogue follows within its 2-minute cache, and the public site within its own cache (or «Оновити сайт»). Nothing is rebuilt when the result stays the same (for example «Так» on a product 1C already exports).
- **SV-06. Reads.** Admin product details carry `exportToSite` (the result, as now), `exportToSiteOneC` and `siteVisibility` (`asOneC`, `shown`, `hidden`). The admin list keeps `exportToSite` and its filter by the result, unchanged. Site model product rows carry `siteVisibility`, so the model page marks a manual choice.
- **SV-07. Rollout without a jump.** The migration copies the current `ExportToSite` into `ExportToSiteOneC` and sets every product to `AsOneC`, so nothing on the site changes on deploy.

**Rate limit.** A cheap signed-in Admin or Seo call: the global soft limit is enough (rate limit rules). **Idempotency.** It sets a state (not money, stock, an order, a numbered document or a message): a repeat gives the same state and changes nothing; the admin keeps a pending lock. **Concurrency.** Last write wins on one column of one product; two people choosing different values for one product is acceptable, the latter is what they see.

## API

| Operation | Method and path | Body | Answer |
| --- | --- | --- | --- |
| `setAdminProductSiteVisibility` | `PUT api/admin/products/{id}/site-visibility` | `siteVisibility`: `asOneC`, `shown` or `hidden` | 200 `AdminProductSiteVisibilityResponse` (`exportToSite`, `exportToSiteOneC`, `siteVisibility`); 400 unknown value; 403; 404 |

Policy `CanManageSiteCatalog` (Admin or Seo), as the product slug.

## Data

`catalog."Products"`: new `ExportToSiteOneC` (bool, default false, filled from `ExportToSite` by the migration) and `SiteVisibility` (int, default 0 = `AsOneC`). Migration `20261214134548_ProductSiteVisibility` is additive (Down puts the 1C value back into `ExportToSite`); the previous release ignores both columns (while it still runs, its sync writes `ExportToSite` from 1C as before).

## File-role map

| Role | File |
| --- | --- |
| Domain | `Catalog.Domain/Products/Product.cs` (create and 1C update write the 1C value), `Product.SiteVisibility.cs` (choice, result), `ProductSiteVisibility.cs` (enum) |
| Contract | `Catalog.Contracts/Products/SiteVisibility/` (request, response, wire values); `AdminProductDetailsDto` gets `ExportToSiteOneC` and `SiteVisibility`, `SiteModelDtos` product row gets `SiteVisibility` |
| Command | `Features/Products/Commands/SetProductSiteVisibility/` (command, validator, handler, `ActiveProductByIdSpec`); `Features/Products/Shared/ProductSiteVisibilityNames.cs` (domain ↔ wire) |
| Endpoint | `Catalog.Api/Endpoints/Products/SetAdminProductSiteVisibility/` |
| Reads | `GetAdminProductBySlugHandler`, `SiteModelMapper` / `SiteModelStateReader` / `SiteModelSnapshot` |
| Data | `ProductConfiguration`, migration `ProductSiteVisibility` |
| Tests | unit `tests/UnitTests/Catalog/Products/` (`ProductSiteVisibilityTests`, `SetProductSiteVisibilityValidatorTests`); integration `tests/IntegrationTests/Catalog/SiteModels/ProductSiteVisibilityApiTests.cs` |

## Scenarios

- **SC-01 (SV-02, SV-04).** 1C says no; «Так» → the product is on the site and in its model; «Як в 1С» → it is gone again.
- **SC-02 (SV-02, SV-04).** 1C says yes; «Ні» → the product is not on the site, not in the public model, not in the sitemap or feed.
- **SC-03 (SV-03).** A product set to «Ні» gets «yes» from the next 1C sync: it stays hidden, and the admin shows «в 1С: Так».
- **SC-04 (SV-04).** Choosing the same value again changes nothing (`UpdatedAt` stays).
- **SC-05 (SV-07).** After the migration every product has `AsOneC`, and `ExportToSite` equals `ExportToSiteOneC`.

## Evidence

Unit `tests/UnitTests/Catalog/Products/` (9 domain tests SC-01–SC-04, SV-01, AF-01; 6 validator cases), integration `ProductSiteVisibilityApiTests` (6: Admin and Seo allowed, Manager 403, anonymous 401, SC-01 over HTTP with the details read, 400 unknown value, 404 unknown product). All Catalog integration tests with PostgreSQL (the migration applied by Testcontainers), `OpenApiDocumentRulesTests`, `RateLimitCoverageTests`, `ApiContractTests`: 182/182. Architecture tests 78/78. `check_doc_links.py`, `check_module_maps.py` pass.

## Final audit (2026-12-14, backend-code-audit, scope: this change)

Quality targets read first: writes P95 1 159 ms against 2 s, reads P95 328 ms against 1 s (2026-11-19), about 2 330 products. The new write is rare (admin, a few a day); when the result changes it rebuilds the product list (one transaction, as after a retail price upload) and the site models (as after a manual attribute), both already run after every 1C sync. Public reads keep reading one boolean column, so no read target moves.

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-01 | Medium | A 1C sync that loaded a product before an admin change saved the old result over it; `UpdateFromOneC` compared only the 1C value, so the wrong `ExportToSite` stayed until 1C changed the flag. | Fixed: the sync also compares the stored result with the computed one and puts it right; test `OneCSync_PutsAWrongResultRight_AF01`. |
| AF-02 | Low | The command makes three commits: the product, then the list rebuild, then the models. If it stops after the first, the choice is saved and the list and models catch up at the next rebuild (every 1C sync, or the next change). | Accepted: the stored choice and result are the truth; the other two are read copies that every sync rebuilds. |
| AF-03 | Info | The idempotency audit table did not name this update. | Fixed: row «Updates» in the idempotency rules. |

Checked without findings: module boundaries (Catalog only, no new reference), DDD (the result is computed only in the `Product` root; the choice changes only through `SetSiteVisibility`, which returns `DomainResult`; typed `ProductId`; an enum, not a value object, since it has no rule of its own), CQRS (the command goes through the aggregate; reads stay projections), validation (FluentValidation with a Ukrainian message; the domain refuses an undefined value too), errors (`Result` + `ToHttpResult`, no HTTP in Application), folder axiom (architecture tests; new `Products/Commands/SetProductSiteVisibility/`, `Contracts/Products/SiteVisibility/`, tests `Catalog/Products/`, no one-file folders), database (one tracked load by key, one `SaveChanges`, additive migration with defaults and a data copy, so the previous release keeps working; Down restores the 1C value), concurrency (last write wins on one product, AF-01 for the sync), idempotency (a repeat changes nothing and rebuilds nothing), rate limit (global soft limit for a cheap signed-in call; `RateLimitCoverageTests` pass), OpenAPI rules, access (`CanManageSiteCatalog` with a test per role), no new ADR or C4 element.
