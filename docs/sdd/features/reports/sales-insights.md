# Sales insights over two years

**Static code check:** 2026-12-17. **Module:** Reports. **Spec:** [reports/002](../../specs/reports/002-sales-insights/README.md).

With 2025 and 2026 stored, the Admin «Звіти» answers questions the month reports of [sales analysis](sales-analysis.md) do not: what grew or fell against the same months last year (R-17) and which buyers came, came back, were lost or kept buying (R-18). Every figure is in dollars; hryvnia lines are left out before grouping.

## Structure and relationships

[InsightsEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/Insights/InsightsEndpoints.cs) maps the read endpoints into the admin group `/api/admin/reports/sales` (tag `AdminReports`, permission `reports.sales`, rate limit `HeavyOperation`): `GET year-over-year` (`getAdminSalesYearOverYear`) and `GET buyer-flow` (`getAdminSalesBuyerFlow`).

Each query takes a period of whole months `from`–`to` (at most 24). [SalesPeriod](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/SalesPeriod.cs) reads the stored months once, answers 404 when no month of the period is stored, gives the base (the same months a year earlier, `hasLastYear`) and scales the base of a running last month to the same share of days (I-1, I-2). [SalesPeriodValidator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/SalesPeriodValidator.cs) and [InsightPageValidator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/InsightPaging.cs) check the period, the search and the page (25, 50 or 100 rows); [InsightNames](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/InsightNames.cs) reads the linked Admin codes and matches every search word in the name or the code (I-3). Handlers group the dollar lines in SQL into [KeyMonthSum](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/KeyMonthSum.cs) rows (one per key and month) and hand them to a pure calculator.

- [GetYearOverYearHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetYearOverYear/GetYearOverYearHandler.cs) reads products or buyers by month over the period and its base; [YearOverYearCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetYearOverYear/YearOverYearCalculator.cs) gives the totals, the growth, decline and new groups, the 8 biggest growth and decline, and the page of a group with each row's months.
- [GetBuyerFlowHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetBuyerFlow/GetBuyerFlowHandler.cs) reads every buyer by month over all stored months; [BuyerFlowCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetBuyerFlow/BuyerFlowCalculator.cs) sorts them into new, returned, lost (only when the stored months show the gap) and regular, counts new and lost buyers by month, and names the page's windows, for which the handler reads the products once to find each row's biggest product.

## Code structure

```text
src/Modules/Reports/
├── Reports.Api/Endpoints/Insights/                          # InsightsEndpoints
│   ├── GetAdminYearOverYear/                                # GET year-over-year (R-17)
│   └── GetAdminBuyerFlow/                                   # GET buyer-flow (R-18)
└── Reports.Application/Features/Insights/
    ├── Shared/                                              # SalesPeriod, validators, paging, names, KeyMonthSum
    ├── Queries/GetYearOverYear/                             # YearOverYearCalculator (R-17)
    └── Queries/GetBuyerFlow/                                # BuyerFlowCalculator (R-18)
```

## Data

Read only: `reports.SalesMonths`, `reports.SalesLines` and `reports.NameLinks` of [Reports: sales months, uploads and name links](../../architecture/data-model/reports-sales.md); no table or migration of its own. Contract: [OpenAPI](../../contracts/openapi.json).

## Tests

- Unit: [InsightsSharedTests](../../../../tests/UnitTests/Reports/Application/Insights/InsightsSharedTests.cs), [YearOverYearCalculatorTests](../../../../tests/UnitTests/Reports/Application/Insights/YearOverYearCalculatorTests.cs), [BuyerFlowCalculatorTests](../../../../tests/UnitTests/Reports/Application/Insights/BuyerFlowCalculatorTests.cs), validators in [ReportsValidatorTests](../../../../tests/UnitTests/Reports/Application/ReportsValidatorTests.cs) — `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Reports"`.
- API: [ReportsInsightsApiTests](../../../../tests/IntegrationTests/Reports/ReportsInsightsApiTests.cs) on in-memory stores ([ReportsTestHost](../../../../tests/IntegrationTests/Reports/ReportsTestHost.cs)), no Docker — `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Reports"`.
