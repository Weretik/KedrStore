# Sales analysis

**Static code check:** 2026-12-16. **Module:** Reports. **Spec:** [reports/001](../../specs/reports/001-sales-analysis/README.md).

The owner uploads the 1C report «Покупатель - Товар» (group KEDR) as `.xlsx`: one 1C export, or the whole «Sale Kedr» Google spreadsheet downloaded as `.xlsx`, where every tab is one month. A month uploaded again replaces the stored one. The Admin then shows the quantity and turnover of each product by month with filters by product and buyer, the products that sell noticeably below («провисання») or above («понаднормові») their usual month, and the names of the report linked with the Admin products and clients.

## Structure and relationships

All endpoints are under `/api/admin/reports/sales` (tag `AdminReports`, permission `reports.sales`), mapped by [SalesMonthsEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/SalesMonths/SalesMonthsEndpoints.cs), [DeviationsEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/Deviations/DeviationsEndpoints.cs) and [NameLinksEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/NameLinks/NameLinksEndpoints.cs). [UploadKeysEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/UploadKeys/UploadKeysEndpoints.cs) make, show and revoke the upload key under `/api/admin/reports/upload-key` (R-12); the script's upload [UploadSalesMonthsByKeyEndpoint](../../../../src/Modules/Reports/Reports.Api/Endpoints/SalesMonths/UploadSalesMonthsByKey/UploadSalesMonthsByKeyEndpoint.cs) at `POST /api/reports/sales/months` is anonymous: `CheckUploadKeyHandler` looks the `X-Reports-Key` header up by its hash ([UploadKey](../../../../src/Modules/Reports/Reports.Domain/UploadKeys/UploadKey.cs)), then the same `UploadSalesMonthCommand` runs.

The upload goes to [UploadSalesMonthHandler](../../../../src/Modules/Reports/Reports.Application/Features/SalesMonths/Commands/UploadSalesMonth/UploadSalesMonthHandler.cs): [OpenXmlSalesReportReader](../../../../src/Modules/Reports/Reports.Infrastructure/Integrations/Excel/OpenXmlSalesReportReader.cs) gives columns A–F of every row of every tab as text, [SalesReportParser](../../../../src/Modules/Reports/Reports.Application/Features/SalesMonths/Commands/UploadSalesMonth/SalesReportParser.cs) finds, per tab, the period, the header, buyer rows (column F filled) and their product rows up to «Итого», and reads 1C numbers such as «1'453.50 USD .». [SalesMonth](../../../../src/Modules/Reports/Reports.Domain/SalesMonths/SalesMonth.cs) is created or has its lines replaced; the same product of one buyer twice is summed. [ReportName](../../../../src/Modules/Reports/Reports.Domain/Names/ReportName.cs) keeps each name with its key (lower case, single spaces). [AutoLinker](../../../../src/Modules/Reports/Reports.Application/Features/NameLinks/Shared/AutoLinker.cs) then links new names to the only Admin product or client with the same key, read through the [INameDirectory](../../../../src/Modules/Reports/Reports.Application/Abstractions/Directory/INameDirectory.cs) adapters over `ICatalogProductNames` and `ICounterpartyNames`; everything is saved once.

[GetSalesByMonthHandler](../../../../src/Modules/Reports/Reports.Application/Features/SalesMonths/Queries/GetSalesByMonth/GetSalesByMonthHandler.cs) pages products by turnover in SQL and sums their lines by month and currency; `monthTotals` sums every filtered product by month for the admin chart (R-11). [GetSalesDeviationsHandler](../../../../src/Modules/Reports/Reports.Application/Features/Deviations/Queries/GetSalesDeviations/GetSalesDeviationsHandler.cs) sums each product over all buyers for the month and up to 12 stored months before it, and [DeviationRules](../../../../src/Modules/Reports/Reports.Application/Features/Deviations/Queries/GetSalesDeviations/DeviationRules.cs) compares them: «зазвичай» is the average with zero months, scaled to a part of a month; a product sold in fewer than half of the months (or fewer than two) is rare. [LinkNameHandler](../../../../src/Modules/Reports/Reports.Application/Features/NameLinks/Commands/LinkName/LinkNameHandler.cs) stores a person's choice, which wins over the automatic link ([NameLink](../../../../src/Modules/Reports/Reports.Domain/NameLinks/NameLink.cs)). [MarkNameNotInAdminHandler](../../../../src/Modules/Reports/Reports.Application/Features/NameLinks/Commands/MarkNameNotInAdmin/MarkNameNotInAdminHandler.cs) marks a buyer that 1C does not send to the site (`PUT name-links/not-in-admin`, R-10): the link row has no target and `NotInAdmin`; on each upload `AutoLinker` looks up the marked buyers again and gives the same row the client once it appears.

## Code structure

```text
src/Modules/Reports/
├── Reports.Api/
│   ├── Endpoints/SalesMonths/                    # upload, months, by-month, buyers
│   ├── Endpoints/Deviations/                     # deviations
│   ├── Endpoints/NameLinks/                      # name links, candidates, link by hand; Shared/ kind parameter
│   ├── Endpoints/UploadKeys/                     # upload key: show, make, revoke (R-12)
│   └── DependencyInjection/ReportsModule.cs      # AddReportsModule, MapReportsEndpoints
├── Reports.Application/
│   ├── Abstractions/{Persistence,Files,Directory}/  # read context, repository, report reader, name directories
│   ├── Features/SalesMonths/Commands/UploadSalesMonth/  # parser, handler, spec, validator
│   ├── Features/SalesMonths/Queries/{GetSalesMonths,GetSalesByMonth,GetSalesBuyers}/
│   ├── Features/Deviations/Queries/GetSalesDeviations/  # DeviationRules
│   └── Features/NameLinks/{Commands/LinkName,Queries/GetNameLinks,Queries/GetLinkCandidates,Shared}/
├── Reports.Contracts/                            # empty until another module needs Reports
├── Reports.Domain/{SalesMonths,SalesMonths/Lines,Names,NameLinks}/
└── Reports.Infrastructure/
    ├── Persistence/ReportsDbContext.cs           # schema reports, own migration history
    ├── Persistence/{SalesMonths,NameLinks}/*Configuration.cs
    ├── Integrations/Excel/OpenXmlSalesReportReader.cs
    ├── Adapters/{Catalog,Sales}/                 # name directories over the other modules' contracts
    ├── DependencyInjection/ReportsInfrastructure.cs
    └── Migrations/*_InitialReports.cs
```

## Structure diagram

```mermaid
flowchart LR
    Upload[POST months .xlsx] --> Reader[OpenXmlSalesReportReader]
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

[Reports: sales months and name links](../../architecture/data-model/reports-sales.md). Contract: [OpenAPI](../../contracts/openapi.json).

## Tests

- Unit: [SalesReportParserTests](../../../../tests/UnitTests/Reports/Application/SalesReportParserTests.cs), [DeviationRulesTests](../../../../tests/UnitTests/Reports/Application/DeviationRulesTests.cs), [AutoLinkerTests](../../../../tests/UnitTests/Reports/Application/AutoLinkerTests.cs), [ReportsValidatorTests](../../../../tests/UnitTests/Reports/Application/ReportsValidatorTests.cs), [SalesMonthTests](../../../../tests/UnitTests/Reports/Domain/SalesMonthTests.cs), [ReportNameTests](../../../../tests/UnitTests/Reports/Domain/ReportNameTests.cs), [NameLinkTests](../../../../tests/UnitTests/Reports/Domain/NameLinkTests.cs) — `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Reports"`.
- API: [ReportsApiTests](../../../../tests/IntegrationTests/Reports/ReportsApiTests.cs) on in-memory stores with fixed products and clients ([ReportsTestHost](../../../../tests/IntegrationTests/Reports/ReportsTestHost.cs)), no Docker — `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Reports"`.
