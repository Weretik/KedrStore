using System.Globalization;
using Microsoft.Extensions.Logging;
using Reports.Application.Abstractions.Files;
using Reports.Application.Features.NameLinks.Shared;

namespace Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

/// <summary>
/// R-13: one upload «в обробці». Reads the file, refuses a bad one as a whole (R-1), stores each month in its own save
/// and forgets it before the next (R-4), links the names (R-7), then marks the upload «готово» with the result or
/// «помилка» with the reason.
/// </summary>
public sealed class SalesUploadProcessor(
    IReportsRepository<SalesUpload> uploads,
    IReportsRepository<SalesMonth> months,
    IReportsChangeTracker tracker,
    ISalesReportReader reader,
    AutoLinker linker,
    TimeProvider clock,
    ILogger<SalesUploadProcessor> logger)
{
    private const int MaxSkippedExamples = 20;

    /// <summary>The upload must be «в обробці» and saved so; answers its final status.</summary>
    public async Task<SalesUploadStatus> ProcessAsync(SalesUpload upload, CancellationToken cancellationToken)
    {
        var id = upload.Id;
        var fileName = upload.FileName;
        var content = upload.Content ?? [];
        tracker.Clear();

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
                    return await FailAsync(id, WithStored(month.Error!.Message, stored), cancellationToken);
                stored.Add(month.Value.Stored);
                foreach (var line in month.Value.Lines)
                {
                    products.TryAdd(line.Product.Key, line.Product);
                    buyers.TryAdd(line.Buyer.Key, line.Buyer);
                }

                lines += month.Value.Lines.Count;
                tracker.Clear();
            }

            var now = clock.GetUtcNow();
            unlinkedProducts = await linker.LinkAsync(NameLinkKind.Product, products.Values.ToList(), now, cancellationToken);
            unlinkedBuyers = await linker.LinkAsync(NameLinkKind.Buyer, buyers.Values.ToList(), now, cancellationToken);
            await months.SaveChangesAsync(cancellationToken);
            tracker.Clear();
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogError(error, "Reports: sales upload {UploadId} failed while saving", id.Value);
            tracker.Clear();
            return await FailAsync(id, WithStored("Не вдалося зберегти звіт. Спробуйте завантажити файл ще раз.", stored),
                cancellationToken);
        }

        var skipped = SalesFileTabs.Skipped(tabs.Value);
        var result = new SalesUploadResult(stored, lines, buyers.Count, products.Count, unlinkedProducts,
            unlinkedBuyers, skipped.Count, skipped.Take(MaxSkippedExamples).ToList());
        return await FinishAsync(id, upload => upload.Complete(result, clock.GetUtcNow()), cancellationToken);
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
        var now = clock.GetUtcNow();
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

    private Task<SalesUploadStatus> FailAsync(SalesUploadId id, string reason, CancellationToken cancellationToken) =>
        FinishAsync(id, upload => upload.Fail(reason, clock.GetUtcNow()), cancellationToken);

    private async Task<SalesUploadStatus> FinishAsync(SalesUploadId id, Func<SalesUpload, DomainResult> finish,
        CancellationToken cancellationToken)
    {
        tracker.Clear();
        var upload = await uploads.GetByIdAsync(id, cancellationToken)
                     ?? throw new InvalidOperationException($"Sales upload {id.Value} disappeared while processing.");
        var finished = finish(upload);
        if (finished.IsFailure)
            throw new InvalidOperationException($"Sales upload {id.Value}: {finished.Error!.Message}");
        await uploads.SaveChangesAsync(cancellationToken);
        tracker.Clear();
        return upload.Status;
    }

    /// <summary>A failure after some months names the months already stored (R-13).</summary>
    private static string WithStored(string reason, IReadOnlyList<SalesUploadMonth> stored) =>
        stored.Count == 0
            ? reason
            : $"{reason} Уже збережено місяці: {string.Join(", ", stored.Select(month => month.Month.ToString("MM.yyyy", CultureInfo.InvariantCulture)))}.";

    private sealed record StoredMonth(SalesUploadMonth Stored, IReadOnlyList<SalesLine> Lines);
}
