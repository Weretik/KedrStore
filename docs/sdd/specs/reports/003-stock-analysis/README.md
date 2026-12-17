# Reports 003 — Stock and purchase analysis («Склад»)

**Status:** accepted by the owner 2026-12-17 («концепт готов начинай реализовывать хоть и с мультиагентами»; concept: 14 pictures and the reference scripts `final.py`, `owner.py`, `metrics2.py`, `metrics3.py`, `match.py` in the project files). **Module:** Reports (existing, specs [001](../001-sales-analysis/README.md), [002](../002-sales-insights/README.md)). **Final audit:** [code-audit/audit.md](code-audit/audit.md).

## Goal and boundaries

The owner wants to see where the money lies in the warehouse, what was bought too much or too little, what to buy for the next month, how fast each group turns, and where the 1C movement and the sold quantities do not agree. The source is the 1C 7.7 report «Ведомость по товарам» («Рух товарів», kept in a Google spreadsheet, one tab per month) next to the sales already stored by reports/001.

In scope: upload of the movement file through the existing upload queue, the stored movement months, the sales-name → 1C-code matching (manual links, «Не товар», codes the Admin does not know yet, «Не потрібен»), and twelve read-only analysis endpoints. **Dollars only**, stock money «за ціною продажу» (no purchase prices exist).

Out of scope: purchase prices, suppliers, writing anything to Catalog, the mobile app, reading the Google spreadsheet from the server.

## Owner rules

- Money in «Звіти» only in USD. Stock money = quantity × the product's sales price (S-7).
- Analysis is by **whole months**: the chosen month `M` is a whole stored movement month; the default is the newest one. A running (partial) month is stored and listed with `isPartial`, never analysed as `M`; it gives only «stock now» for the forecast.
- Every list pages with 25, 50 or 100 rows (default 50) and answers `total`; every answer names its months so the UI titles each block with its period.

## Rules

### Upload and storage

- **S-1 Movement file.** An `.xlsx` up to 20 MB; every non-empty tab is one month. The period `dd.mm.yy - dd.mm.yy` comes from the tab name, else from the first three rows; both dates in one calendar month (a partial month such as `01.12.26 - 17.12.26` is allowed). Rows: title, «По управленческому учету…», «Одновременно по всем складам.», the header `Товар/Склад/Документ | Код | Начальный Остаток | Приход | Расход | Конечный Остаток` (the row whose first cell starts with «Товар» and second with «Код»), then data up to «Итого». A row with exactly **one** filled cell is a group header; a product's group is the last header above it. A product row has a name (1C adds ` (шт.)`), a code of digits (the 1C code = Admin `ProductId`) and four numbers; an empty number is 0, a negative number is kept and reported (S-3). A row whose code is not digits or whose number cannot be read is skipped with «Рядок N: …» (the first 20 kept, with the tab when the file has several tabs). The same code twice in one tab is one row with the sums (first name and group). A tab without a period, a header or any product row refuses the whole file before any month is stored, naming the tab; one month on two tabs refuses it too.
- **S-2 Queue.** The upload is the same queued flow as sales (001 R-13): the request checks only that the file is an `.xlsx` (zip) up to 20 MB, stores a **stock upload** «в черзі» with the outbox message `reports.stock-upload-queued` in one save and answers 202. The task «Обробка завантажень звітів» (key `reports-sales-uploads`, unchanged; it now takes sales uploads, then stock uploads, oldest first) stores each month in its own save, replacing a stored month (S-4), and ends the upload «готово» with the result or «помилка» with the reason (naming the months already stored). Interrupted uploads go back to the queue at most 3 times. The file is deleted when the upload finishes.
- **S-3 Result.** months (month, period, `isPartial`, `replaced`, rows, codes, negative rows), rows, codes, `newCodes` (codes no month stored before the upload had), skipped rows + first 20, negative rows (any of start, in, out, end < 0) + first 20 «`code` name: прихід …, розхід …, кінець …».
- **S-4 Replace.** A stored month is replaced as a whole by a new upload of the same month (period, rows, skipped count); the result says `replaced`.
- **S-5 Months.** `GET stock/months`: per stored month, newest first — period, `isPartial`, rows, codes, `newCodes` (codes absent from every earlier stored month), `negativeRows` (+ up to 20 rows), `skippedRows`, totals of in, out and end, `discrepancies` (codes with S-15 difference that month), `startMismatches` (codes whose start ≠ the previous stored month's end, when that month is the calendar month before), source file and upload time.

### Matching sales names with codes

- **S-6 Resolution.** A sales product name (its key, 001 R-3) gets a 1C code in this order: 1) a **manual code link** (wins; «Не товар» means no code), 2) the product `NameLink` of 001 R-7/R-8 with an Admin product (product id = code), 3) the same normalised name in any stored movement month (key without the unit in brackets, 001 R-7; the newest month wins). Sold quantity of a code-month = the sum of all lines resolved to that code (every currency); dollars = the dollar lines only.
- **S-7 Price.** p = dollar turnover ÷ dollar quantity over the 12 months up to `M`; with no dollar sale there, over 24 months; else none («немає ціни», money 0).
- **S-8 Names without a code.** `GET stock/code-links?search&page&pageSize`: sales names that S-6 does not resolve and that are not «Не товар», by dollars descending: name, key, months with a sale, last month, quantity, dollars, and up to 3 suggestions from the movement names (similarity 0–100 %). A suggestion's `verdict`: `same` («Так, це він», green) when the words that differ are only from {kedr, class, no, name, акція/акцiя}; else `otherSize` when a differing word has a digit (size or model, `13*9`, `100*75`, `8913`), `otherColour` when it is a colour or finish code or word (SN, CP, AB, BK, MAB, PB, SB, SS, CR, NI, BL, ZN, ZCN, ZG, black, mat, чорний, білий, …), else `extraWord`; the differing words are listed. Summary: names without a pair, of them with a suggestion ≥ 90 %, names already resolved.
- **S-9 Manual link.** `PUT stock/code-links` `{name, code?, notProduct?}`: a code links the name (the code must be in a stored movement month, else 404); `notProduct: true` marks «Не товар» (the name leaves the list, sells under no code); neither removes the manual link (the name goes back to S-6 steps 2–3). The name must be in the stored sales (404). A repeat sets the same state.
- **S-10 Codes without product.** `GET stock/codes-without-product?search&page&pageSize`: movement codes the Admin catalog does not have (one read of `ICatalogProductNames` through the product name directory, never one call per code), not marked «Не потрібен»: code, newest name and group, first month, stock now; newest first. `PUT stock/codes-without-product/{code}` `{hidden}` marks or unmarks «Не потрібен».

### Analysis (as of the end of `M`; reference `final.py`)

Notation: the **window** is the stored movement months among the 12 calendar months up to `M`; `avgN` = sold quantity over the N calendar months up to `M` ÷ N (unstored months count 0); stock = max(0, end of `M`); `ns` = whole months without a sale counting back from `M` (sold in `M` → 0; never sold → every month from the first stored month).

- **S-11 Під замовлення.** In the window: at least 6 active months (in > 0 or out > 0), |in − out| ≤ max(1, 5 % of out) in ≥ 80 % of them, and the highest end ≤ max(2, 5 % of the highest out). Listed apart; never slow, overbought, underbought or forecast.
- **S-12 Slow («Залежі»).** `noSales N` (N = 3/6/12): stock > 0 and `ns ≥ N`. `overYear`: stock > 0, `ns < 3`, avg12 > 0 and stock > 12 × avg12. Reason: last sale month, last incoming batch (month, qty) up to `M`, cover = stock ÷ avg12 (null = «продажів не було»), `incomingWithoutSales` (an incoming in the 12 months up to `M` with no sale in them); action `sellOff` when `ns ≥ 12`, else `offer`. Trend: for each window month k, the stock money (price at `M`) and count of codes with end > 0 and no sale in the 3 months up to k.
- **S-13 Overbought («Перекупили»).** A window month k with in > 0, avg6 before k (the 6 months before k) > 0, end > 6 × avg, end − in ≤ 6 × avg and in ≥ 3 × avg; extra = end − 3 × avg, money = extra × p, next batch ≤ max(1, round(3 × avg)); per code the month with the most money.
- **S-14 Underbought («Не докупили»).** avg12 ≥ 5 per month; every window month with end ≤ 0 adds lost = max(0, avg12 − sold that month); money = lost × p; keep minimum = round(avg12).
- **S-15 Discrepancies («Розбіжності»).** Per code and window month: diff = movement «Расход» − sold quantity; a code is listed when |diff| ≥ 1 in some month. Totals out, sold, diff (sum), money = |diff| × p; direction `moreOut` (diff > 0) or `moreSold`; reason `soldWithoutOut` (out 0, sold > 0), `bigOutWithoutSale` (sold 0, out ≥ 50), else `moreOut`/`moreSold`. Per month the number of codes; the month with the most and its share.
- **S-16 Seasonality.** Dollars of every whole stored sales month (all lines, resolved or not); per calendar month the average over its years; index = value ÷ mean of the calendar months that have data (1.00 for a month without data). Also the dollars of each year by month for the chart.
- **S-17 Forecast («Що закупити»).** `month` = the month to buy for (default: the month after the newest whole movement month); its base `M` = the newest whole movement month before it. For each code not S-11, not slow (`ns ≥ 3` with stock) and with avg12 ≥ 3 (reference): forecast(t) = avg12 × index(t) for the target and the next two months; need = sum over `cover` months (1–3, default 1); stock now = the end of the newest stored movement month (a running month included); buy = need − stock now when > 0; money = buy × p; days of stock = stock now ÷ (avg12 ÷ 30.4); sold the same month last year. Summary: count, pieces, money, the target month's index change, codes left out (S-11 and slow).
- **S-18 Turnover («Оборотність»).** Store: stock money at `M` ÷ the average monthly dollars of all sales over 12 months up to `M` (months and days, 30.4 per month). Groups (the code's newest movement group): stock money, average monthly dollars of its codes, months of cover (null without sales), slow money (S-12 `noSales 3`), products, and the cover of each window month (end money ÷ that month's dollars). Groups over 3 months: count and money; the slowest group. Groups by cover descending (no sales first), paged.
- **S-19 ABC × stability.** Codes with dollars in the 12 months up to `M`, by those dollars descending: A while the share before the row < 80 %, B < 95 %, C the rest (002 R-19). Stability over the stored calendar months of the 24 up to `M`: ≥ 8 months without a sale = `rare`, else coefficient of variation < 0.5 = `even`, else `jumps`. Matrix 3 × 3 (count, dollars, share); rows filtered by `class`, `stability`, group and search, with 24 months sold, average per month, stock, `toOrder` (S-11).
- **S-20 Summary.** Tiles: stock money and pieces (change against the previous month and the first window month), slow `noSales 3` (count, money, change, whether the window's highest), underbought (count, pieces, money), overbought (count, pieces, money); the window series of stock money and sales dollars as percents of the first window month; the 5 groups with the longest cover and the store's cover; «що вирішити» (the slowest group over 6 months with money, overbought, slow over 12 months and 3–12 months, underbought with the biggest example, data: discrepancies of the worst month and the sales names without a code); top 5 slow (money), overbought (cover), underbought (lost pieces), discrepancies in `M` (diff).
- **S-21 Product.** `GET stock/products/{code}`: name, group, `M`, stock and stock now, avg12, cover, price, money, last sale, `ns`, last incoming, status (`toOrder`, `slow`, `overYear`, `overbought`, `underbought`, `normal`), recommendation (`doNotBuy` with `until` = `M` + the whole months of cover and `quantity` = the next batch at most round(3 × avg12) for `overYear` and `overbought`; `keepMinimum` with round(avg12) for `underbought`; `sellOff` (`ns ≥ 12`) or `offer` for `slow`; `none` otherwise), the 24 months up to `M` (sold, in, out, end) and the top 5 buyers of the 24 months (quantity, last month). 404 when the code has no movement and no sale.
- **S-22 Groups.** `GET stock/groups`: every group of the newest movement row per code, with the number of codes, by name.

### Access, repeats and rate limits

- **S-23 Access.** Group `/api/admin/reports/stock`, tag `AdminReports`, permission `reports.sales` (the existing Reports permission; a separate stock permission is a later owner decision). `WithName`/`WithSummary`/`Produces<T>`/`ProducesProblem`; FluentValidation with Ukrainian messages; `month` is `YYYY-MM` (or a full date of that month); 404 «Рух товарів ще не завантажено.» when no whole movement month is stored, 404 «Цей місяць руху товарів не завантажено повністю.» for a month that is not a stored whole month.

## Design

| Layer | Files |
| --- | --- |
| Domain | `Uploads/{QueuedUpload<TId,TResult>, UploadStatus, UploadErrors}` (the shared upload state machine, generalised from `SalesUpload`); `SalesUploads/{SalesUpload, SalesUploadId, SalesUploadResult}`; `StockUploads/{StockUpload (root), StockUploadId (Guid v7), StockUploadResult}`; `StockMonths/{StockMonth (root: period, partial, source, skipped count, rows replaced only through it), StockMonthId, StockMonthErrors, StockCode (value)}` + `StockMonths/Rows/{StockRow, StockRowId, StockRowData}`; `CodeLinks/{CodeLink (root: name key → code or «Не товар»), CodeLinkId, CodeLinkErrors, HiddenStockCode (root: «Не потрібен»), HiddenStockCodeId}` |
| Application | `Features/Uploads/{Files (ReportFileUpload, ReportFileRules), Messages (SalesUploadQueued, StockUploadQueued, ReportUploadsTask), Queue (ProcessReportUploadsJob, UploadQueue<T>, UploadsInStatusSpec<T>)}`; `Features/StockUploads/{Commands/QueueStockUpload, Queries/GetStockUploads, Queries/GetStockUpload, Queries/GetStockMonths (StockMonthChecks), Shared, Jobs/ProcessStockUploads (StockUploadProcessor, MovementReportParser, MovementFileTabs, StockMonthWithRowsSpec)}`; `Features/CodeLinks/{Commands/SetCodeLink, Commands/SetCodeHidden, Queries/GetCodeLinks (CodeSuggestions), Queries/GetCodesWithoutProduct, Shared (NameSimilarity, SuggestionVerdict, CodeLinkByKeySpec, HiddenStockCodeSpec)}`; `Features/StockAnalysis/Shared/{Data (StockDataLoader, StockDataBuilder, StockData, ProductSeries, CodeResolver, StockTimeline), Rules (StockScope, StockRules, ToOrderRule, SlowRules, PurchaseRules, DiscrepancyRules), Input (StockMonthQuery, StockListQuery, StockFilter)}` and one folder per query `Features/StockAnalysis/Queries/{GetStockSummary, GetSlowStock, GetStockPurchases, GetStockForecast, GetStockTurnover, GetStockDiscrepancies, GetStockProduct, GetStockGroups, GetStockAbc}` (query, handler, validator, pure calculator, DTO). The reader port is generalised: `Abstractions/Files/{IReportFileReader, ReportSheet, ReportRow}` |
| Infrastructure | `Persistence/StockMonths/{StockMonthConfiguration, StockRowConfiguration}`, `Persistence/StockUploads/StockUploadConfiguration`, `Persistence/CodeLinks/{CodeLinkConfiguration, HiddenStockCodeConfiguration}`, migration `ReportsStockAnalysis`; `Adapters/Scheduling/UploadTaskStarter<T>` (outbox handler for both messages); `Integrations/Excel/OpenXmlReportReader` (renamed) |
| Api | `Endpoints/StockData/` (`StockDataEndpoints`: upload, uploads, upload, months, code links get/put, codes without product get/put) and `Endpoints/StockAnalysis/` (`StockAnalysisEndpoints`: summary, slow, purchases, forecast, turnover, discrepancies, abc, products/{code}, groups); `Endpoints/StockMonthParameter` beside `QueryEnum` |
| Host.Jobs | `Tasks/Sales/SalesUploadsTaskRunner` runs `ProcessReportUploadsJob` |

### DB schema (`reports`, migration `ReportsStockAnalysis`)

| Table | Columns | Keys and indexes |
| --- | --- | --- |
| `StockMonths` | `Id` bigint identity, `Month` date, `PeriodFrom` date, `PeriodTo` date, `IsPartial` bool, `SourceName` varchar(260), `SkippedRows` int, audit columns | PK; unique `Month` |
| `StockRows` | `Id` bigint identity, `StockMonthId` FK cascade, `Month` date (copied), `Code` varchar(20), `Name` varchar(300), `Group` varchar(300) null, `Start`, `In`, `Out`, `End` numeric(18,3) | PK; `(StockMonthId)`; `(Code, Month)`; `(Month)` |
| `StockUploads` | as `SalesUploads` without `Source`: `Id` uuid, `FileName`, `Size`, `Status` varchar(16), `Attempts`, `StartedAt`, `FinishedAt`, `Error`, `Content` bytea, `Result` jsonb, audit columns | PK; `(Status, CreatedAt)`; `(CreatedAt)` |
| `CodeLinks` | `Id` bigint identity, `NameKey` varchar(300), `Name` varchar(300), `Code` varchar(20) null, `NotProduct` bool, audit columns | PK; unique `NameKey`; check `Code IS NOT NULL OR NotProduct` |
| `HiddenStockCodes` | `Id` bigint identity, `Code` varchar(20), audit columns | PK; unique `Code` |

Additive only (expand): the previous release keeps working; no data moves. Size: about 1 200 rows a month, 24 months ≈ 29 000 rows.

### Reads and performance

Every analysis query makes the same five reads through `StockDataLoader`: stored movement and sales months (short), every stock row as a projection (≈ 29 000 rows), sales grouped in SQL by product key and month (quantity, dollars, dollar quantity), the manual code links and the product name links (short). `products/{code}` adds one read of the top buyers grouped in SQL. Calculators work in memory (the brief's «computed in memory — the data is small»); paging is in memory over the computed rows (database rules known deviation, as reports/002 AF-007). Target: P95 under 2 s for two stored years, proposed like 002 (to confirm with the owner; measure `GET /api/admin/reports/stock/*` on Cloud Run after deploy). `code-links` scores every unresolved name (the summary counts the names with a suggestion ≥ 90 %): an index of movement names by word picks the 20 sharing the most words per name before the longest-common-subsequence score (cut-off 60 %, as the reference's similar ratio).

### Rate limits (decision per endpoint)

| Endpoint | Policy | Why |
| --- | --- | --- |
| `POST stock/uploads` (`uploadAdminStockFile`) | `Upload` | file upload |
| `GET stock/uploads`, `GET stock/uploads/{id}` | global | cheap signed-in reads, polled every 15 s |
| `GET stock/months` | `HeavyOperation` | reads every row and the sales to count discrepancies |
| `GET stock/code-links` | `HeavyOperation` | similarity over movement names |
| `PUT stock/code-links`, `PUT stock/codes-without-product/{code}` | global | cheap signed-in writes |
| `GET stock/codes-without-product` | `HeavyOperation` | reads the whole catalog list and all rows |
| `GET stock/summary`, `slow`, `purchases`, `forecast`, `turnover`, `discrepancies`, `abc`, `products/{code}` | `HeavyOperation` | report over two years of rows and sales |
| `GET stock/groups` | global | one grouped read |

### Repeats (idempotency decision)

The upload follows the sales upload decision (001 R-12, R-13, owner 2026-12-16): **no `Idempotency-Key`**. A repeated request stores a second upload whose processing replaces the same months with the same rows (S-4), so a repeat cannot double anything; the upload is not an order, money, stock movement or a message outside. The outbox message only asks for a run (a repeated delivery answers «already requested»). `PUT code-links` and `PUT codes-without-product/{code}` set one state (a repeat changes nothing); a race of two first links on one name stops at the unique index `NameKey` (or `Code`) and answers 409 «Цю назву щойно зіставлено…». Reads repeat freely.

## Tests (written first)

- Unit (`tests/UnitTests/Reports/`): `Domain/StockMonthTests` (S-1 merge, S-4 replace, partial month), `Domain/CodeLinkTests` (S-9), `Application/Stock/Movement/MovementReportParserTests` (group headers, empty numbers = 0, negatives, tab and title period incl. `01.12.26 - 17.12.26`, skipped rows, refusals), `Application/Stock/Matching/{CodeResolverTests, NameSimilarityTests}` (S-6 order, S-8 verdicts), `Application/Stock/Analysis/{StockRulesTests (avg, price, ns, S-11), SlowAndPurchasesTests (S-12…S-14), DiscrepancyAndForecastTests (S-15…S-17), TurnoverAndAbcTests (S-18, S-19), SummaryAndProductTests (S-20, S-21)}`, validators in `Application/Stock/StockValidatorTests`.
- API: `tests/IntegrationTests/Reports/StockApiTests` (upload through the queue and the task, months, slow, product, code links, access) on the in-memory host.
