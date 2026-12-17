# Stock and purchase analysis

**Static code check:** 2026-12-17. **Module:** Reports. **Spec:** [reports/003](../../specs/reports/003-stock-analysis/README.md).

The owner uploads the 1C movement report «Рух товарів» («Ведомость по товарам»: start, in, out and end of every 1C code per month) next to the sales of [Sales analysis](sales-analysis.md). Reports joins both by the 1C code and answers what lies in stock without selling («Залежі»), what was bought too much or too little («Закупки»), what to buy for the next month («Що закупити»), how many months of stock the store and each group hold («Оборотність»), where the movement «Расход» and the sold quantity differ («Розбіжності»), which products matter and how evenly they sell (importance × stability), and one product's stock block. Analysis is by whole months; money is in dollars at the product's sales price.

## Structure and relationships

[StockDataEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/StockData/StockDataEndpoints.cs) and [StockAnalysisEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/StockAnalysis/StockAnalysisEndpoints.cs) map the group `/api/admin/reports/stock` (tag `AdminReports`, permission `reports.sales`). The upload is rate limited `Upload`; the reads that load every stored row are `ReportRead` (per signed-in user); the groups, the uploads and the two `PUT`s use the global limit.

**Upload.** `POST uploads` sends [QueueStockUploadHandler](../../../../src/Modules/Reports/Reports.Application/Features/StockUploads/Commands/QueueStockUpload/QueueStockUploadHandler.cs) (S-2): the shared [ReportFileRules](../../../../src/Modules/Reports/Reports.Application/Features/Uploads/Files/ReportFileRules.cs) check the file (`.xlsx`, a zip, up to 20 MB), a [StockUpload](../../../../src/Modules/Reports/Reports.Domain/StockUploads/StockUpload.cs) «в черзі» and the outbox message `reports.stock-upload-queued` are saved together, and the answer is 202. Both upload kinds share the state machine [QueuedUpload](../../../../src/Modules/Reports/Reports.Domain/Uploads/QueuedUpload.cs) and the queue base [UploadQueue](../../../../src/Modules/Reports/Reports.Application/Features/Uploads/Queue/UploadQueue.cs). [UploadTaskStarter](../../../../src/Modules/Reports/Reports.Infrastructure/Adapters/Scheduling/UploadTaskStarter.cs) asks «Фонові задачі» to run the task `reports-sales-uploads` («Обробка завантажень звітів»), whose [ProcessReportUploadsJob](../../../../src/Modules/Reports/Reports.Application/Features/Uploads/Queue/ProcessReportUploadsJob.cs) processes the sales uploads, then the stock uploads through [StockUploadProcessor](../../../../src/Modules/Reports/Reports.Application/Features/StockUploads/Jobs/ProcessStockUploads/StockUploadProcessor.cs). [OpenXmlReportReader](../../../../src/Modules/Reports/Reports.Infrastructure/Integrations/Excel/OpenXmlReportReader.cs) gives every tab's rows as text, [MovementFileTabs](../../../../src/Modules/Reports/Reports.Application/Features/StockUploads/Jobs/ProcessStockUploads/MovementFileTabs.cs) and [MovementReportParser](../../../../src/Modules/Reports/Reports.Application/Features/StockUploads/Jobs/ProcessStockUploads/MovementReportParser.cs) read the period (tab name or the first rows, a running month allowed), the group headers and the product rows up to «Итого» (S-1). Each [StockMonth](../../../../src/Modules/Reports/Reports.Domain/StockMonths/StockMonth.cs) is created or replaced as a whole in its own save (S-4); the same code twice is summed; [StockCode](../../../../src/Modules/Reports/Reports.Domain/StockMonths/StockCode.cs) keeps digits without leading zeros. The result names the months, new codes, skipped and negative rows (S-3). `GET uploads` and `GET uploads/{id}` show the status; `GET months` ([StockMonthChecks](../../../../src/Modules/Reports/Reports.Application/Features/StockUploads/Queries/GetStockMonths/StockMonthChecks.cs), S-5) lists every stored month with its checks.

**Codes of sales names.** [StockDataLoader](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Data/StockDataLoader.cs) makes the five reads every analysis shares (months, movement rows, sales grouped in SQL by name key and month, manual code links, product name links) and [StockDataBuilder](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Data/StockDataBuilder.cs) joins them into one series per code. [CodeResolver](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Data/CodeResolver.cs) gives a sales name its code: a manual [CodeLink](../../../../src/Modules/Reports/Reports.Domain/CodeLinks/CodeLink.cs) (or «Не товар»), then the product `NameLink`, then the same movement name without the unit (S-6). `GET code-links` lists the names left over with up to 3 suggestions ([CodeSuggestions](../../../../src/Modules/Reports/Reports.Application/Features/CodeLinks/Queries/GetCodeLinks/CodeSuggestions.cs), [NameSimilarity](../../../../src/Modules/Reports/Reports.Application/Features/CodeLinks/Shared/NameSimilarity.cs), [SuggestionVerdicts](../../../../src/Modules/Reports/Reports.Application/Features/CodeLinks/Shared/SuggestionVerdict.cs), S-8); `PUT code-links` links, marks «Не товар» or unlinks (S-9). `GET codes-without-product` reads every Admin product once through the product name directory over `ICatalogProductNames` and lists the movement codes it lacks; `PUT codes-without-product/{code}` marks one «Не потрібен» ([HiddenStockCode](../../../../src/Modules/Reports/Reports.Domain/CodeLinks/HiddenStockCode.cs), S-10).

**Analysis.** [StockScope](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Rules/StockScope.cs) picks the whole month `M` (default the newest; 404 for a running or missing month) and its window, the stored whole months among the 12 up to `M`, and caches each code's price and «під замовлення». The pure rules are [StockRules](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Rules/StockRules.cs) (averages, price, stock, months without sales), [ToOrderRule](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Rules/ToOrderRule.cs) (S-11), [SlowRules](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Rules/SlowRules.cs) (S-12), [PurchaseRules](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Rules/PurchaseRules.cs) (S-13, S-14) and [DiscrepancyRules](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Shared/Rules/DiscrepancyRules.cs) (S-15). Each read has a handler and a pure calculator: `GET summary` ([SummaryCalculator](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetStockSummary/SummaryCalculator.cs), S-20), `GET slow` ([SlowStockCalculator](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetSlowStock/SlowStockCalculator.cs)), `GET purchases` ([PurchasesCalculator](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetStockPurchases/PurchasesCalculator.cs)), `GET forecast` ([ForecastCalculator](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetStockForecast/ForecastCalculator.cs) with [SeasonIndex](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetStockForecast/SeasonIndex.cs), S-16, S-17), `GET turnover` ([TurnoverCalculator](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetStockTurnover/TurnoverCalculator.cs), S-18), `GET discrepancies` ([DiscrepanciesCalculator](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetStockDiscrepancies/DiscrepanciesCalculator.cs)), `GET abc` ([StockAbcCalculator](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetStockAbc/StockAbcCalculator.cs), S-19), `GET products/{code}` ([StockProductCalculator](../../../../src/Modules/Reports/Reports.Application/Features/StockAnalysis/Queries/GetStockProduct/StockProductCalculator.cs) and the top buyers read in SQL, S-21) and `GET groups` (S-22). Lists filter by group and search in memory and page with 25, 50 or 100 rows.

## Code structure

```text
src/Modules/Reports/
├── Reports.Api/
│   ├── Endpoints/StockData/        # upload, uploads, months, code links, codes without product
│   ├── Endpoints/StockAnalysis/    # summary, slow, purchases, forecast, turnover, discrepancies, abc, product, groups
│   └── Endpoints/StockMonthParameter.cs  # `month` = YYYY-MM or a date of it
├── Reports.Application/
│   ├── Features/Uploads/{Files,Messages,Queue}/   # shared with sales: file rules, messages, task key, job, queue base
│   ├── Features/StockUploads/{Commands/QueueStockUpload,Queries/GetStockUploads,Queries/GetStockUpload,Queries/GetStockMonths,Shared,Jobs/ProcessStockUploads}/
│   ├── Features/CodeLinks/{Commands/SetCodeLink,Commands/SetCodeHidden,Queries/GetCodeLinks,Queries/GetCodesWithoutProduct,Shared}/
│   └── Features/StockAnalysis/{Shared/Data,Shared/Rules,Shared/Input,Queries/*}/
├── Reports.Domain/{Uploads,StockUploads,StockMonths,StockMonths/Rows,CodeLinks}/
└── Reports.Infrastructure/
    ├── Persistence/{StockMonths,StockUploads,CodeLinks}/*Configuration.cs
    └── Migrations/*_ReportsStockAnalysis.cs
```

## Structure diagram

```mermaid
flowchart LR
    Upload[POST stock/uploads .xlsx] --> Queue[StockUpload в черзі + outbox]
    Queue -->|tick| Starter[UploadTaskStarter]
    Starter -->|Scheduling.Contracts| Task[task reports-sales-uploads]
    Task --> Reader[OpenXmlReportReader]
    Reader --> Parser[MovementReportParser]
    Parser --> Month[StockMonth create or replace]
    Month --> Db[(schema reports)]
    Reads[GET summary, slow, purchases, …] --> Loader[StockDataLoader]
    Loader --> Db
    Loader --> Resolver[CodeResolver: manual, NameLink, movement name]
    Resolver --> Rules[StockScope + rules + calculators]
    Links[GET/PUT code-links] --> Db
    Codes[GET codes-without-product] --> Dir[INameDirectory]
    Dir -->|Catalog.Contracts| Catalog[(Catalog products)]
```

## Tests

- Unit: `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Reports"` — `Domain/{StockMonthTests,CodeLinkTests}`, `Application/Stock/{Movement,Matching,Analysis}/*`, `Application/Stock/StockValidatorTests`.
- API (in-memory host, no Docker): `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Reports.StockApiTests"`.

## Data

[Reports: movement months, stock uploads and code links](../../architecture/data-model/reports-stock.md). Contract: [OpenAPI](../../contracts/openapi.json).
