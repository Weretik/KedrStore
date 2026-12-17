using Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;
using Reports.Application.Features.StockUploads.Jobs.ProcessStockUploads;

namespace Reports.Application.Features.Uploads.Queue;

/// <summary>
/// The task «Обробка завантажень звітів» (reports/001 R-13, reports/003 S-2): the sales queue, then the movement queue,
/// each until none is left. Answers the short summary «Фонові задачі» shows.
/// </summary>
public sealed class ProcessReportUploadsJob(SalesUploadProcessor sales, StockUploadProcessor stock)
{
    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var (salesDone, salesFailed) = await sales.RunAsync(cancellationToken);
        var (stockDone, stockFailed) = await stock.RunAsync(cancellationToken);
        int done = salesDone + stockDone, failed = salesFailed + stockFailed;

        if (done == 0 && failed == 0)
            return "Немає файлів у черзі.";
        return failed == 0
            ? $"Оброблено файлів: {done}."
            : $"Оброблено файлів: {done}; з помилкою: {failed}.";
    }
}
