namespace Reports.Application.Features.StockUploads.Jobs.ProcessStockUploads;

/// <summary>One stored movement month with its rows, so the upload replaces them (S-4).</summary>
public sealed class StockMonthWithRowsSpec : SingleResultSpecification<StockMonth>
{
    public StockMonthWithRowsSpec(DateOnly month) =>
        Query.Where(stockMonth => stockMonth.Month == month).Include(stockMonth => stockMonth.Rows);
}
