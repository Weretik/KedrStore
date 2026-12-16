namespace Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;

/// <summary>The stored months of the file with their lines, so a new upload replaces them (R-4).</summary>
public sealed class SalesMonthsWithLinesSpec : Specification<SalesMonth>
{
    public SalesMonthsWithLinesSpec(IReadOnlyCollection<DateOnly> months) =>
        Query.Where(salesMonth => months.Contains(salesMonth.Month)).Include(salesMonth => salesMonth.Lines);
}
