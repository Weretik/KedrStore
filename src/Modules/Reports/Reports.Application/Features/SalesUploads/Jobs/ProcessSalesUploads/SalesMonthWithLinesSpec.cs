namespace Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

/// <summary>One stored month with its lines, so the upload replaces them (R-4); one month at a time keeps memory low.</summary>
public sealed class SalesMonthWithLinesSpec : SingleResultSpecification<SalesMonth>
{
    public SalesMonthWithLinesSpec(DateOnly month) =>
        Query.Where(salesMonth => salesMonth.Month == month).Include(salesMonth => salesMonth.Lines);
}
