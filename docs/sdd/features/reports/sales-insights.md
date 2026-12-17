# Sales insights over two years

**Static code check:** 2026-12-17. **Module:** Reports. **Spec:** [reports/002](../../specs/reports/002-sales-insights/README.md).

With 2025 and 2026 stored, the Admin «Звіти» answers questions the month reports of [sales analysis](sales-analysis.md) do not: what grew or fell against the same months last year (R-17), which buyers came, came back, were lost or kept buying (R-18), which products and buyers make the turnover (ABC, R-19), when each product sells best (seasonality, R-20) and what else to offer a buyer (R-21). Every figure is in dollars; hryvnia lines are left out before grouping. Shares and percents are 0–100 with one decimal (I-7).

## Structure and relationships

[InsightsEndpoints](../../../../src/Modules/Reports/Reports.Api/Endpoints/Insights/InsightsEndpoints.cs) maps the read endpoints into the admin group `/api/admin/reports/sales` (tag `AdminReports`, permission `reports.sales`, rate limit `HeavyOperation`): `GET year-over-year` (`getAdminSalesYearOverYear`), `GET buyer-flow` (`getAdminSalesBuyerFlow`), `GET abc` (`getAdminSalesAbc`), `GET seasonality` (`getAdminSalesSeasonality`) and `GET buyer-suggestions` (`getAdminSalesBuyerSuggestions`).

Year over year, buyer flow and ABC take a period of whole months `from`–`to` (at most 24). [SalesPeriod](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/SalesPeriod.cs) reads the stored months once, answers 404 when no month of the period is stored, gives the base (the same months a year earlier, `hasLastYear`) and scales the base of a running last month to the same share of days (I-1, I-2); seasonality and suggestions use its one read of the stored months (`LoadStoredAsync`). [SalesPeriodValidator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/SalesPeriodValidator.cs) and [InsightPageValidator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/InsightPaging.cs) check the period, the search and the page (25, 50 or 100 rows); [InsightNames](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/InsightNames.cs) reads the linked Admin codes and matches every search word in the name or the code (I-3). Handlers group the dollar lines in SQL into [KeyMonthSum](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/KeyMonthSum.cs) rows (one per key and month, `KeyMonthSum.LoadAsync`) and hand them to a pure calculator; [InsightPercent](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Shared/InsightPercent.cs) rounds every share and percent. The search and the page run in memory over the grouped rows (I-4), because the totals and summaries need every row and the code comes from `NameLinks`.

- [GetYearOverYearHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetYearOverYear/GetYearOverYearHandler.cs) reads products or buyers by month over the period and its base; [YearOverYearCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetYearOverYear/YearOverYearCalculator.cs) gives the totals, the growth, decline and new groups, the 8 biggest growth and decline, and the page of a group with each row's months.
- [GetBuyerFlowHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetBuyerFlow/GetBuyerFlowHandler.cs) reads every buyer by month over all stored months; [BuyerFlowCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetBuyerFlow/BuyerFlowCalculator.cs) sorts them into new, returned, lost (only when the stored months show the gap) and regular, counts new and lost buyers by month, and names the page's windows, for which the handler reads the products once to find each row's biggest product.
- [GetSalesAbcHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetSalesAbc/GetSalesAbcHandler.cs) (`GET abc`) sums each product or buyer per month of the period and of its base, and [AbcCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetSalesAbc/AbcCalculator.cs) gives classes A/B/C (80 % and 95 %), the pareto curve (up to 200 points), last year's class over the same base as year over year and, for buyers, the concentration (top 10, next 40, the rest, top 5).
- [GetSalesSeasonalityHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetSalesSeasonality/GetSalesSeasonalityHandler.cs) (`GET seasonality`) sums each product per whole stored month (none read with fewer than 12), and [SeasonalityCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetSalesSeasonality/SeasonalityCalculator.cs) gives the month indexes, the two-month peak with `buyBefore`, the overall index and the products whose season comes soon.
- [GetBuyerSuggestionsHandler](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetBuyerSuggestions/GetBuyerSuggestionsHandler.cs) (`GET buyer-suggestions`) reads the buyer's products by month and every buyer's products over the 12 newest stored months, and [SuggestionsCalculator](../../../../src/Modules/Reports/Reports.Application/Features/Insights/Queries/GetBuyerSuggestions/SuggestionsCalculator.cs) finds similar buyers (at least half of this buyer's products, the 20 closest), what at least two of them take and this buyer does not, and what this buyer stopped taking.

## Code structure

```text
src/Modules/Reports/
├── Reports.Api/Endpoints/Insights/                          # InsightsEndpoints
│   ├── GetAdminYearOverYear/                                # GET year-over-year (R-17)
│   ├── GetAdminBuyerFlow/                                   # GET buyer-flow (R-18)
│   ├── GetAdminSalesAbc/                                    # GET abc (R-19)
│   ├── GetAdminSeasonality/                                 # GET seasonality (R-20)
│   └── GetAdminBuyerSuggestions/                            # GET buyer-suggestions (R-21)
└── Reports.Application/Features/Insights/
    ├── Shared/                                              # SalesPeriod, validators, paging, names, KeyMonthSum, percents
    ├── Queries/GetYearOverYear/                             # YearOverYearCalculator (R-17)
    ├── Queries/GetBuyerFlow/                                # BuyerFlowCalculator (R-18)
    ├── Queries/GetSalesAbc/                                 # AbcCalculator (R-19)
    ├── Queries/GetSalesSeasonality/                         # SeasonalityCalculator (R-20)
    └── Queries/GetBuyerSuggestions/                         # SuggestionsCalculator (R-21)
```

## Data

Read only: `reports.SalesMonths`, `reports.SalesLines` and `reports.NameLinks` of [Reports: sales months, uploads and name links](../../architecture/data-model/reports-sales.md); no table or migration of its own. Contract: [OpenAPI](../../contracts/openapi.json).

## Tests

- Unit: [InsightsSharedTests](../../../../tests/UnitTests/Reports/Application/Insights/InsightsSharedTests.cs), [YearOverYearCalculatorTests](../../../../tests/UnitTests/Reports/Application/Insights/YearOverYearCalculatorTests.cs), [BuyerFlowCalculatorTests](../../../../tests/UnitTests/Reports/Application/Insights/BuyerFlowCalculatorTests.cs), [AbcCalculatorTests](../../../../tests/UnitTests/Reports/Application/Insights/AbcCalculatorTests.cs), [SeasonalityCalculatorTests](../../../../tests/UnitTests/Reports/Application/Insights/SeasonalityCalculatorTests.cs), [SuggestionsCalculatorTests](../../../../tests/UnitTests/Reports/Application/Insights/SuggestionsCalculatorTests.cs), validators of all five queries in [ReportsValidatorTests](../../../../tests/UnitTests/Reports/Application/ReportsValidatorTests.cs) — `dotnet test tests/UnitTests/UnitTests.csproj --filter "FullyQualifiedName~UnitTests.Reports"`.
- API: [ReportsInsightsApiTests](../../../../tests/IntegrationTests/Reports/ReportsInsightsApiTests.cs) (R-17, R-18) and [ReportsInsightsBuyersApiTests](../../../../tests/IntegrationTests/Reports/ReportsInsightsBuyersApiTests.cs) (R-19–R-21) on in-memory stores ([ReportsTestHost](../../../../tests/IntegrationTests/Reports/ReportsTestHost.cs)), no Docker — `dotnet test tests/IntegrationTests/IntegrationTests.csproj --filter "FullyQualifiedName~IntegrationTests.Reports"`.
