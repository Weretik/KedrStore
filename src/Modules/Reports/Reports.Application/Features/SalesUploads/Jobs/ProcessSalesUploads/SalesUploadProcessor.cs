using Microsoft.Extensions.Logging;
using Reports.Application.Abstractions.Files;
using Reports.Application.Features.NameLinks.Shared;
using Reports.Application.Features.Uploads.Queue;

namespace Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

/// <summary>
/// R-13: the sales queue. One upload «в обробці»: reads the file, refuses a bad one as a whole (R-1), stores each month
/// in its own save and forgets it before the next (R-4), links the names (R-7), then marks the upload «готово» with
/// the result or «помилка» with the reason.
/// </summary>
public sealed class SalesUploadProcessor(
    IReportsRepository<SalesUpload> uploads,
    IReportsRepository<SalesMonth> months,
    IReportsChangeTracker tracker,
    IReportFileReader reader,
    AutoLinker linker,
    TimeProvider clock,
    ILogger<SalesUploadProcessor> logger)
    : UploadQueue<SalesUpload, SalesUploadId, SalesUploadResult>(uploads, tracker, clock)
{
    private const int MaxSkippedExamples = 20;

    protected override async Task<UploadStatus> ProcessAsync(SalesUpload upload, CancellationToken cancellationToken)
    {
        var id = upload.Id;
        var fileName = upload.FileName;
        var content = upload.Content ?? [];
        Tracker.Clear();

        var tabs = Read(content);
        if (!tabs.IsSuccess)
            return await FailAsync(id, string.Join(" ", tabs.ValidationErrors.Select(error => error.ErrorMessage)),
                cancellationToken);

        var stored = new List<SalesUploadMonth>();
        var products = new Dictionary<string, ReportName>(StringComparer.Ordinal);
        var buyers = new Dictionary<string, ReportName>(StringComparer.Ordinal);
        var lines = 0;
        int unlinkedProducts, unlinkedBuyers;
        try
        {
            foreach (var tab in tabs.Value)
            {
                var month = await StoreMonthAsync(tab.Report, fileName, cancellationToken);
                if (!month.IsSuccess)
                    return await FailAsync(id, WithStored(month.Error!.Message, stored.Select(item => item.Month)),
                        cancellationToken);
                stored.Add(month.Value.Stored);
                foreach (var line in month.Value.Lines)
                {
                    products.TryAdd(line.Product.Key, line.Product);
                    buyers.TryAdd(line.Buyer.Key, line.Buyer);
                }

                lines += month.Value.Lines.Count;
                Tracker.Clear();
            }

            var now = Clock.GetUtcNow();
            unlinkedProducts = await linker.LinkAsync(NameLinkKind.Product, products.Values.ToList(), now, cancellationToken);
            unlinkedBuyers = await linker.LinkAsync(NameLinkKind.Buyer, buyers.Values.ToList(), now, cancellationToken);
            await months.SaveChangesAsync(cancellationToken);
            Tracker.Clear();
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogError(error, "Reports: sales upload {UploadId} failed while saving", id.Value);
            Tracker.Clear();
            return await FailAsync(id, WithStored("Не вдалося зберегти звіт. Спробуйте завантажити файл ще раз.",
                stored.Select(item => item.Month)), cancellationToken);
        }

        var skipped = SalesFileTabs.Skipped(tabs.Value);
        var result = new SalesUploadResult(stored, lines, buyers.Count, products.Count, unlinkedProducts,
            unlinkedBuyers, skipped.Count, skipped.Take(MaxSkippedExamples).ToList());
        return await CompleteAsync(id, result, cancellationToken);
    }

    private Result<IReadOnlyList<ParsedTab>> Read(byte[] content)
    {
        using var stream = new MemoryStream(content, writable: false);
        var read = reader.Read(stream);
        return read.IsSuccess
            ? SalesFileTabs.Parse(read.Value)
            : Result<IReadOnlyList<ParsedTab>>.Invalid(read.ValidationErrors.ToArray());
    }

    /// <summary>Creates the month or replaces its lines, and saves it.</summary>
    private async Task<DomainResult<StoredMonth>> StoreMonthAsync(ParsedSalesReport report, string fileName,
        CancellationToken cancellationToken)
    {
        var now = Clock.GetUtcNow();
        var month = await months.FirstOrDefaultAsync(new SalesMonthWithLinesSpec(report.Period.Month), cancellationToken);
        var replaced = month is not null;
        if (month is null)
        {
            var created = SalesMonth.Create(report.Period, fileName, report.Lines, now);
            if (created.IsFailure)
                return created.Error!;
            month = created.Value;
            await months.AddAsync(month, cancellationToken);
        }
        else
        {
            var changed = month.Replace(report.Period, fileName, report.Lines, now);
            if (changed.IsFailure)
                return changed.Error!;
        }

        await months.SaveChangesAsync(cancellationToken);
        return new StoredMonth(
            new SalesUploadMonth(month.Month, month.PeriodFrom, month.PeriodTo, replaced, month.Lines.Count),
            month.Lines.ToList());
    }

    private sealed record StoredMonth(SalesUploadMonth Stored, IReadOnlyList<SalesLine> Lines);
}
