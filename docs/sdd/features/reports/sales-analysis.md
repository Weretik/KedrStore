# Sales analysis

**Static code check:** 2026-12-16. **Module:** Reports. **Spec:** [reports/001](../../specs/reports/001-sales-analysis/README.md).

The owner uploads the 1C report «Покупатель - Товар» (group KEDR) as `.xlsx`: one 1C export, or the whole «Sale Kedr» Google spreadsheet downloaded as `.xlsx`, where every tab is one month. The upload only queues the file and answers at once; the background task «Обробка завантажень продажів» stores the months (R-13). A month uploaded again replaces the stored one. The Admin then shows the quantity and turnover of each product by month with filters by product and buyer, the products that sell noticeably below («провисання») or above («понаднормові») their usual month, and the names of the report linked with the Admin products and clients.

## Structure and relationships

The admin endpoints are under `/api/admin/reports/sales` (tag `AdminReports`, permission `reports.sales`), mapped by [SalesUploadsEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/SalesUploads/SalesUploadsEndpoints.cs) (upload, uploads, one upload), [SalesMonthsEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/SalesMonths/SalesMonthsEndpoints.cs), [DeviationsEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/Deviations/DeviationsEndpoints.cs) and [NameLinksEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/NameLinks/NameLinksEndpoints.cs). The file is uploaded only from the admin page: the PowerShell upload with a key (R-12) was removed on 2026-12-16 at the owner's request.

The upload sends [QueueSalesUploadHandler](../../../../src/Modules/Reports/Reports.Application/Features/SalesUploads/Commands/QueueSalesUpload/QueueSalesUploadHandler.cs) (R-13): it checks that the file is a zip, stores a [SalesUpload](../../../../src/Modules/Reports/Reports.Domain/SalesUploads/SalesUpload.cs) «в черзі» with the file and, in the same save, the outbox message `reports.sales-upload-queued`, and answers 202. The scheduler tick delivers the message through [SalesUploadTaskStarter](../../../../src/Modules/Reports/Reports.Infrastructure/Adapters/Scheduling/SalesUploadTaskStarter.cs), which asks `Scheduling.Contracts` `IScheduledTaskRunRequests` to run the task `reports-sales-uploads` (while it runs, the message waits a minute and asks again). The tasks job (Host.Jobs, `SalesUploadsTaskRunner`) runs [ProcessSalesUploadsJob](../../../../src/Modules/Reports/Reports.Application/Features/SalesUploads/Jobs/ProcessSalesUploads/ProcessSalesUploadsJob.cs): uploads a stopped job left «в обробці» wait again, then every waiting upload goes, oldest first, through [SalesUploadProcessor](../../../../src/Modules/Reports/Reports.Application/Features/SalesUploads/Jobs/ProcessSalesUploads/SalesUploadProcessor.cs). [OpenXmlSalesReportReader](../../../../src/Modules/Reports/Reports.Infrastructure/Integrations/Excel/OpenXmlSalesReportReader.cs) gives columns A–F of every row of every tab as text, [SalesReportParser](../../../../src/Modules/Reports/Reports.Application/Features/SalesUploads/Jobs/ProcessSalesUploads/SalesReportParser.cs) finds, per tab, the period, the header, buyer rows (column F filled) and their product rows up to «Итого», and reads 1C numbers such as «1'453.50 USD .»; a bad tab fails the upload before anything is stored. Each [SalesMonth](../../../../src/Modules/Reports/Reports.Domain/SalesMonths/SalesMonth.cs) is created or has its lines replaced and saved on its own, and the change tracker is cleared before the next month; the same product of one buyer twice is summed. [ReportName](../../../../src/Modules/Reports/Reports.Domain/Names/ReportName.cs) keeps each name with its key (lower case, single spaces). [AutoLinker](../../../../src/Modules/Reports/Reports.Application/Features/NameLinks/Shared/AutoLinker.cs) then links new names to the only Admin product or client with the same key, read through the [INameDirectory](../../../../src/Modules/Reports/Reports.Application/Abstractions/Directory/INameDirectory.cs) adapters over `ICatalogProductNames` and `ICounterpartyNames`. The upload ends «готово» with its result or «помилка» with the reason, and its file is dropped. [GetSalesUploadsHandler](../../../../src/Modules/Reports/Reports.Application/Features/SalesUploads/Queries/GetSalesUploads/GetSalesUploadsHandler.cs) lists the last 20 without their files.

[GetSalesOverviewHandler](../../../../src/Modules/Reports/Reports.Application/Features/Overview/Queries/GetSalesOverview/GetSalesOverviewHandler.cs) (`GET overview`, R-14) reads the dollar totals of every stored month, the dollar sums of each product and buyer of the chosen, usual and last-year months, and [OverviewCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Overview/Queries/GetSalesOverview/OverviewCalculator.cs) builds the figures, the drivers, the lost and the new buyers. [StoredMonths](../../../../src/Modules/Reports/Reports.Application/Features/Comparison/StoredMonths.cs) picks the compared months for every report. The deviation report compares products or buyers with «зазвичай» or last year, dollars only for turnover (R-15); [GetSalesDeviationItemHandler](../../../../src/Modules/Reports/Reports.Application/Features/Deviations/Queries/GetSalesDeviationItem/GetSalesDeviationItemHandler.cs) gives one row by month and the buyers or products behind it (R-16).

Sales insights of spec [reports/002](../../specs/reports/002-sales-insights/README.md), dollars only, are mapped by [InsightsEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/Insights/InsightsEndpoints.cs) (`HeavyOperation`). [GetSalesAbcHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetSalesAbc/GetSalesAbcHandler.cs) (`GET abc`, R-19) sums each product or buyer per month of the period and of the same months a year earlier, and [AbcCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetSalesAbc/AbcCalculator.cs) gives classes A/B/C (80 % and 95 %), the pareto curve, last year's class and, for buyers, the concentration. [GetSalesSeasonalityHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetSalesSeasonality/GetSalesSeasonalityHandler.cs) (`GET seasonality`, R-20) sums each product per whole stored month, and [SeasonalityCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetSalesSeasonality/SeasonalityCalculator.cs) gives the month indexes, the peak and the products whose season comes soon. [GetBuyerSuggestionsHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetBuyerSuggestions/GetBuyerSuggestionsHandler.cs) (`GET buyer-suggestions`, R-21) reads the 12 newest stored months, and [SuggestionsCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetBuyerSuggestions/SuggestionsCalculator.cs) finds similar buyers, what they take that this buyer does not, and what this buyer stopped taking.

[GetSalesByMonthHandler](../../../../src/Modules/Reports/Reports.Application/Features/SalesMonths/Queries/GetSalesByMonth/GetSalesByMonthHandler.cs) pages products by turnover in SQL and sums their lines by month and currency; `monthTotals` sums every filtered product by month for the admin chart (R-11). [GetSalesDeviationsHandler](../../../../src/Modules/Reports/Reports.Application/Features/Deviations/Queries/GetSalesDeviations/GetSalesDeviationsHandler.cs) sums each product over all buyers for the month and up to 12 other stored months nearest to it (before or after), and [DeviationRules](../../../../src/Modules/Reports/Reports.Application/Features/Comparison/DeviationRules.cs) compares them: «зазвичай» is the average with zero months, scaled to a part of a month; a product sold in fewer than half of the months (or fewer than two) is rare. [LinkNameHandler](../../../../src/Modules/Reports/Reports.Application/Features/NameLinks/Commands/LinkName/LinkNameHandler.cs) stores a person's choice, which wins over the automatic link ([NameLink](../../../../src/Modules/Reports/Reports.Domain/NameLinks/NameLink.cs)). [MarkNameNotInAdminHandler](../../../../src/Modules/Reports/Reports.Application/Features/NameLinks/Commands/MarkNameNotInAdmin/MarkNameNotInAdminHandler.cs) marks a buyer that 1C does not send to the site (`PUT name-links/not-in-admin`, R-10): the link row has no target and `NotInAdmin`; on each upload `AutoLinker` looks up the marked buyers again and gives the same row the client once it appears.

## Code structure

```text
src/Modules/Reports/
├── Reports.Api/
│   ├── Endpoints/SalesUploads/                   # upload, uploads, upload status (R-13)
│   ├── Endpoints/SalesMonths/                    # months, by-month, buyers
│   ├── Endpoints/Deviations/                     # deviations, one row by month (R-16)
│   ├── Endpoints/Overview/                       # the month at a glance (R-14)
│   ├── Endpoints/Insights/                       # abc, seasonality, buyer-suggestions (spec 002)
│   ├── Endpoints/NameLinks/                      # name links, candidates, link by hand; Shared/ kind parameter
│   └── DependencyInjection/ReportsModule.cs      # AddReportsModule, MapReportsEndpoints
├── Reports.Application/
│   ├── Abstractions/{Persistence,Files,Directory}/  # read context, repository, outbox, change tracker, report reader, name directories
│   ├── Features/SalesUploads/Commands/QueueSalesUpload/  # file into the queue + outbox message
│   ├── Features/SalesUploads/Queries/{GetSalesUploads,GetSalesUpload}/ + Shared/  # status for the page
│   ├── Features/SalesUploads/Jobs/ProcessSalesUploads/  # job, processor, parser, tabs, specs
│   ├── Features/SalesUploads/Messages/            # SalesUploadQueued, task key
│   ├── Features/SalesMonths/Queries/{GetSalesMonths,GetSalesByMonth,GetSalesBuyers}/
│   ├── Features/Comparison/                       # DeviationRules, StoredMonths, base/measure/subject
│   ├── Features/Deviations/Queries/{GetSalesDeviations,GetSalesDeviationItem}/  # products or buyers (R-15, R-16)
│   ├── Features/Overview/Queries/GetSalesOverview/  # OverviewCalculator (R-14)
│   ├── Features/Insights/Queries/{GetSalesAbc,GetSalesSeasonality,GetBuyerSuggestions}/  # calculators (002 R-19–R-21)
│   └── Features/NameLinks/{Commands/LinkName,Queries/GetNameLinks,Queries/GetLinkCandidates,Shared}/
├── Reports.Contracts/                            # empty until another module needs Reports
├── Reports.Domain/{SalesMonths,SalesMonths/Lines,SalesUploads,Names,NameLinks}/
└── Reports.Infrastructure/
    ├── Persistence/ReportsDbContext.cs           # schema reports, own migration history and outbox
    ├── Persistence/ReportsOutbox.cs              # IReportsOutbox over the shared OutboxWriter
    ├── Persistence/{SalesMonths,SalesUploads,NameLinks}/*Configuration.cs
    ├── Integrations/Excel/OpenXmlSalesReportReader.cs
    ├── Adapters/{Catalog,Sales}/                 # name directories over the other modules' contracts
    ├── Adapters/Scheduling/SalesUploadTaskStarter.cs  # outbox handler: asks «Фонові задачі» to run the task
    ├── DependencyInjection/ReportsInfrastructure.cs
    └── Migrations/*_InitialReports.cs
```

## Structure diagram

```mermaid
flowchart LR
    Upload[POST months .xlsx] --> Queue[SalesUpload в черзі + outbox]
    Queue -->|tick| Starter[SalesUploadTaskStarter]
    Starter -->|Scheduling.Contracts| Task[task reports-sales-uploads in kedr-tasks]
    Task --> Reader[OpenXmlSalesReportReader]
    Status[GET uploads] --> Db
    Reader --> Parser[SalesReportParser]
    Parser --> Month[SalesMonth create or replace]
    Month --> Linker[AutoLinker]
    Linker --> Dir[INameDirectory]
    Dir -->|Catalog.Contracts| Catalog[(Catalog products)]
    Dir -->|Sales.Contracts| Sales[(Sales clients)]
    Month --> Db[(schema reports)]
    Linker --> Db
    ByMonth[GET by-month] --> Db
    Deviations[GET deviations] --> Rules[DeviationRules]
    Rules --> Db
    Links[GET/PUT name-links] --> Db
    Links --> Dir
```

## Data

[Reports: sales months, uploads and name links](../../architecture/data-model/reports-sales.md). Contract: [OpenAPI](../../contracts/openapi.json).

## Tests

- Unit: [SalesReportParserTests](../../../../tests/UnitTests/Reports/Application/SalesReportParserTests.cs), [DeviationRulesTests](../../../../tests/UnitTests/Reports/Application/DeviationRulesTests.cs), [AutoLinkerTests](../../../../tests/UnitTests/Reports/Application/AutoLinkerTests.cs), [ReportsValidatorTests](../../../../tests/UnitTests/Reports/Application/ReportsValidatorTests.cs), [SalesMonthTests](../../../../tests/UnitTests/Reports/Domain/SalesMonthTests.cs), [SalesUploadTests](../../../../tests/UnitTests/Reports/Domain/SalesUploadTests.cs), [ReportNameTests](../../../../tests/UnitTests/Reports/Domain/ReportNameTests.cs), [NameLinkTests](../../../../tests/UnitTests/Reports/Domain/NameLinkTests.cs), insights in [Insights/](../../../../tests/UnitTests/Reports/Application/Insights/) — `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Reports"`.
- API: [ReportsApiTests](../../../../tests/IntegrationTests/Reports/ReportsApiTests.cs) and [ReportsInsightsBuyersApiTests](../../../../tests/IntegrationTests/Reports/ReportsInsightsBuyersApiTests.cs) (spec 002 R-19–R-21) and [SalesUploadQueueTests](../../../../tests/IntegrationTests/Reports/SalesUploadQueueTests.cs) (queue, outbox message, stopped job) on in-memory stores with fixed products and clients ([ReportsTestHost](../../../../tests/IntegrationTests/Reports/ReportsTestHost.cs)), no Docker — `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Reports"`.
