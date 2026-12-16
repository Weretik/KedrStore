# Reports 001 — Sales analysis from the 1C sales report

**Status:** implemented 2026-12-16 (owner: «да пусть делает», separate backend module «Звіти», separate menu group in the Admin). **Module:** Reports (new).

## Goal and boundaries

The owner wants to see how much of each product was sold month by month and which products sell noticeably less or more than usual. The source is the 1C report «Покупатель - Товар» for the group KEDR, one month per file, kept today in the Google spreadsheet «Sale Kedr» (one tab per month, «За период с … по …»).

In scope: upload of one month's report as `.xlsx` (a 1C export, or a tab of the spreadsheet downloaded as `.xlsx`), storage by month, «Продажі по місяцях», «Провисання та понаднормові продажі», and linking report names with Admin products and clients.

Out of scope: stock, receivables, reading the Google spreadsheet from the server (needs its own access), deleting a month, the mobile app.

## Module decision

A new module `Reports` (Domain, Application, Infrastructure, Api, Contracts), schema `reports`, own migration history. The uploaded sales are data no existing module owns: they are a copy of a 1C report, not orders (Sales) or products (Catalog), and future owner reports belong here too. Alternatives: Sales (rejected: it owns order taking and clients, and the report lines are not orders) and Catalog (rejected: products only). Product and client names are matched through `Catalog.Contracts` and `Sales.Contracts`; links store the 1C code as a value, with no foreign key.

## Rules

- R-1: the report file is an `.xlsx` up to 10 MB; every non-empty worksheet is one month (one 1C export, or the whole «Sale Kedr» spreadsheet downloaded with a tab per month, added 2026-12-16). Each month of the file is stored in the same request; a tab that is not a report, or one month on two tabs, refuses the whole file and names the tab. On each tab, row 1 holds the period «За период с dd.MM.yy по dd.MM.yy»; both dates are in one calendar month, which is the report's month. The header row is the row whose first cell starts with «Покупатель». Below it, a row with column F filled is a buyer; a row with column F empty and column A filled is a product of the last buyer; «Итого» in column A ends the report. Without a period, a header, or any product line the file is refused with a reason in Ukrainian.
- R-2: numbers come as text such as «1'453.50 USD    .» or «400.000    .»: apostrophes, spaces, letters and the trailing dot are dropped; the letters give the currency (`USD`; none or «грн» is `UAH`). A number cell is read as is. 1C writes a product without a sale in the period as «.» in both number columns (or leaves them empty): such a row is no sale and is left out (owner's year file, 2026-12-16). A product row whose quantity or turnover cannot be read is skipped, not the whole file: the answer counts the skipped rows and lists the first 20 with tab and row number; a tab with no readable product row is refused.
- R-3: a name is kept as written; its key is the name in lower case with spaces trimmed and runs of spaces made one. The same product of the same buyer twice in one file is summed.
- R-4: uploading a month that is already stored replaces all its lines in one transaction; the answer says whether the month was new or replaced.
- R-5: «Продажі по місяцях» returns, for the products that match the product words and the buyer (both optional, every word must match), the quantity and the turnover of every stored month, products ordered by total turnover, 50 per page. Turnover is summed per currency, never across currencies.
- R-6: «Провисання та понаднормові продажі» takes a stored month, a threshold in percent (5–300, default 30) and a measure (quantity or turnover). For each product summed over all buyers, «зазвичай» is the average of the up to 12 stored months before it, months without sales counted as zero. When the chosen month's period is shorter than the month, «зазвичай» is scaled to the days of the period. A product sold in at least half of those months (and in at least 2) is regular: it sags when this month is at least the threshold below «зазвичай» and is over the norm when at least the threshold above. Other products (new or rare) are listed separately with this month and «зазвичай». Without an earlier month every product is new.
- R-7: after each upload, every product and buyer name of the module without a link is matched by key with the Admin products (by name) and clients (by name); a name that matches exactly one is linked automatically, others stay unlinked. When no key matches exactly, both names are compared once more without a short unit in brackets at the end (such as «(шт.)», «(пара)», up to 8 characters), because the 1C report adds the unit to product names.
- R-8: the link list shows product or buyer names with their number of lines and their link; by default only unlinked names. A person links a name to a product or client chosen from a search over the Admin products or clients; the link is kept for all months and wins over the automatic one; the same call changes a link.
- R-9: every endpoint is for the administrator only (`RequireAdminRole`).
- R-11 (owner, 2026-12-16, charts): «Продажі по місяцях» also returns `monthTotals`: every product the filters keep (not only the page), summed by month, quantity and turnover per currency, for the admin chart.
- R-12 (owner, 2026-12-16, PowerShell): a script on the owner's computer can upload the same file without signing in: `POST /api/reports/sales/months` with the header `X-Reports-Key`. The key is made and revoked by the administrator in «Завантаження продажів»; it is shown once, only its SHA-256 hash and a 13-character prefix are stored, a new key revokes the earlier one, and the key can do nothing but this upload. A missing, unknown or revoked key answers 401. The admin sees whether a key works, its prefix, when it was made and last used.
- R-10 (owner, 2026-12-16): a buyer that is not in the Admin because 1C does not send it over SOAP (no email, for example) can be marked «Немає на сайті — 1С не передає» from the link list. The mark is kept inside Reports only (no client is created anywhere), the buyer no longer counts as unlinked, and marking drops an earlier link. On every later upload the automatic matching (R-7) looks up all marked buyers again; when 1C has sent a client with the same name, the same link row gets that client, so no duplicate appears. A hand link replaces the mark; a product cannot be marked.

## Design

| Layer | Files |
| --- | --- |
| Domain | `SalesMonths/SalesMonth.cs` (root, lines replaced only through it), `SalesLine.cs`, `SalesMonthId.cs`, `ReportPeriod.cs`, `SalesMonthErrors.cs`; `Names/ReportName.cs`; `NameLinks/NameLink.cs` (root), `NameLinkId.cs`, `NameLinkKind.cs`, `NameLinkErrors.cs`; `UploadKeys/UploadKey.cs` (root), `UploadKeyId.cs`, `UploadKeySecret.cs` |
| Application | `Features/SalesMonths/Commands/UploadSalesMonth` (`SalesReportParser`), `Queries/GetSalesMonths`, `Queries/GetSalesByMonth`, `Queries/GetSalesBuyers`; `Features/Deviations/Queries/GetSalesDeviations` (`DeviationRules`); `Features/UploadKeys/{Commands/CreateUploadKey,Commands/RevokeUploadKey,Commands/CheckUploadKey,Queries/GetUploadKey,Shared}`; `Features/NameLinks/{Commands/LinkName,Commands/MarkNameNotInAdmin,Queries/GetNameLinks,Queries/GetLinkCandidates,Shared/AutoLinker}`; ports `Abstractions/{Persistence,Files,Directory}` |
| Infrastructure | `Persistence/ReportsDbContext.cs` (schema `reports`), configurations by aggregate, migrations `InitialReports`, `BuyerNotInAdminMark` and `ReportsUploadKeys` (table `UploadKeys`, unique hash) (nullable target, `NotInAdmin`, check that a link has a target or the mark); `Integrations/Excel/OpenXmlSalesReportReader.cs`; `Adapters/{Catalog,Sales}` name directories over the other modules' contracts |
| Contracts | `Catalog.Contracts/Names/ICatalogProductNames.cs`, `Sales.Contracts/Names/ICounterpartyNames.cs` (new, small read contracts) |
| Api | `Endpoints/{SalesMonths,Deviations,NameLinks,UploadKeys}/` under `/api/admin/reports/sales` and `/api/admin/reports/upload-key`, tag `AdminReports`, `RequireAdminRole`; `SalesMonths/UploadSalesMonthsByKey` at `/api/reports/sales/months`, anonymous with the upload key (R-12) |

Size and memory: the whole «Sale Kedr» sheet (12 tabs, about 125 000 rows) goes in one upload of at most 20 MB. `OpenXmlSalesReportReader` reads shared strings and sheets element by element (no XML tree, no ClosedXML workbook), and the months are saved in one transaction, so a failed upload changes nothing. Measured 2026-12-16 on a generated 12 × 10 000-line file (2.4 MB): about 9 s for the whole upload, which passed with the .NET heap capped at 256 MB (`DOTNET_GCHeapHardLimit`), below the heap .NET allows in a 512 MiB Cloud Run instance; the read alone keeps about 150 MB of rows alive.

Rate limits: both uploads (admin and by key) use `Upload`, which also limits guessing keys from one address; the by-month and deviation reports use `HeavyOperation`; the other reads are cheap signed-in calls under the global limit. Contract: [OpenAPI](../../../contracts/openapi.json).

Repeats: an upload sets the month from the file (a second upload of the same file gives the same lines) a link sets one target and a mark sets one flag (a repeat changes nothing), so none takes an `Idempotency-Key`. Two uploads of one month at the same moment, or a link racing an automatic link, stop at the unique indexes `(Month)` and `(Kind, NameKey)` or at the replaced lines; the handler catches the save error and answers 409 «Цей місяць саме завантажується…» / «Цю назву щойно зв'язано…» / «Цього покупця щойно зв'язано…».

## Tests

- Unit: `SalesReportParserTests` (R-1…R-3 on real rows, numbers of R-2), `SalesMonthTests` (R-3, R-4), `ReportNameTests` (R-3), `NameLinkTests` (R-8, R-10), `DeviationRulesTests` (R-6), `AutoLinkerTests` (R-7), validators.
- Integration: `ReportsApiTests` (R-4, R-5, R-6, R-8, R-9, R-10, R-11, R-12), `UploadKeyTests` (R-12) on the in-memory API host.

Final audit: [code-audit/audit.md](code-audit/audit.md).
