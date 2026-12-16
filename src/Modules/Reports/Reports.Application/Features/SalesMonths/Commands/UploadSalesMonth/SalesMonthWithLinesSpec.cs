namespace Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;

/// <summary>The stored month with its lines, so a new upload replaces them (R-4).</summary>
public sealed class SalesMonthWithLinesSpec : Specification<SalesMonth>, ISingleResultSpecification<SalesMonth>
{
    public SalesMonthWithLinesSpec(DateOnly month) =>
        Query.Where(salesMonth => salesMonth.Month == month).Include(salesMonth => salesMonth.Lines);
}
