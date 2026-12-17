using Microsoft.Extensions.Logging;
using Reports.Application.Abstractions.Files;
using Reports.Application.Features.Uploads.Queue;

namespace Reports.Application.Features.StockUploads.Jobs.ProcessStockUploads;

/// <summary>
/// S-2: the movement queue. One upload «в обробці»: reads the file, refuses a bad one as a whole (S-1), stores each
/// month in its own save and forgets it before the next (S-4), then marks the upload «готово» with the result (S-3) or
/// «помилка» with the reason.
/// </summary>
public sealed class StockUploadProcessor(
    IReportsRepository<StockUpload> uploads,
    IReportsRepository<StockMonth> months,
    IReadReportsDbContext db,
    IReportsChangeTracker tracker,
    IReportFileReader reader,
    TimeProvider clock,
    ILogger<StockUploadProcessor> logger)
    : UploadQueue<StockUpload, StockUploadId, StockUploadResult>(uploads, tracker, clock)
{
    public const int MaxExamples = 20;

    protected override async Task<UploadStatus> ProcessAsync(StockUpload upload, CancellationToken cancellationToken)
    {
        var id = upload.Id;
        var fileName = upload.FileName;
        var content = upload.Content ?? [];
        Tracker.Clear();

        var tabs = Read(content);
        if (!tabs.IsSuccess)
            return await FailAsync(id, string.Join(" ", tabs.ValidationErrors.Select(error => error.ErrorMessage)),
                cancellationToken);

        var stored = new List<StockUploadMonth>();
        HashSet<string> known;
        try
        {
            known = (await db.StockRows.AsNoTracking().Select(row => row.Code).Distinct()
                .ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
            foreach (var tab in tabs.Value)
            {
                var month = await StoreMonthAsync(tab.Report, fileName, cancellationToken);
                if (month.IsFailure)
                    return await FailAsync(id, WithStored(month.Error!.Message, stored.Select(item => item.Month)),
                        cancellationToken);
                stored.Add(month.Value);
                Tracker.Clear();
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogError(error, "Reports: stock upload {UploadId} failed while saving", id.Value);
            Tracker.Clear();
            return await FailAsync(id, WithStored("Не вдалося зберегти рух товарів. Спробуйте завантажити файл ще раз.",
                stored.Select(item => item.Month)), cancellationToken);
        }

        return await CompleteAsync(id, Result(tabs.Value, stored, known), cancellationToken);
    }

    /// <summary>S-3: the stored months, sizes, codes new to the stored months, skipped and negative rows.</summary>
    public static StockUploadResult Result(IReadOnlyList<ParsedMovementTab> tabs, IReadOnlyList<StockUploadMonth> stored,
        IReadOnlySet<string> knownCodes)
    {
        var rows = tabs.SelectMany(tab => tab.Report.Rows).ToList();
        var codes = rows.Select(row => row.Code.Value).ToHashSet(StringComparer.Ordinal);
        var skipped = MovementFileTabs.WithTab(tabs, report => report.Skipped);
        var negative = MovementFileTabs.WithTab(tabs, report => report.Rows.Where(row => row.IsNegative)
            .Select(row => $"{row.Code.Value} {row.Name}: початок {row.Start:0.###}, прихід {row.In:0.###}, розхід {row.Out:0.###}, кінець {row.End:0.###}"));
        return new StockUploadResult(stored, rows.Count, codes.Count, codes.Count(code => !knownCodes.Contains(code)),
            skipped.Count, skipped.Take(MaxExamples).ToList(), negative.Count, negative.Take(MaxExamples).ToList());
    }

    private Result<IReadOnlyList<ParsedMovementTab>> Read(byte[] content)
    {
        using var stream = new MemoryStream(content, writable: false);
        var read = reader.Read(stream);
        return read.IsSuccess
            ? MovementFileTabs.Parse(read.Value)
            : Result<IReadOnlyList<ParsedMovementTab>>.Invalid(read.ValidationErrors.ToArray());
    }

    /// <summary>Creates the month or replaces its rows, and saves it.</summary>
    private async Task<DomainResult<StockUploadMonth>> StoreMonthAsync(ParsedMovementReport report, string fileName,
        CancellationToken cancellationToken)
    {
        var now = Clock.GetUtcNow();
        var month = await months.FirstOrDefaultAsync(new StockMonthWithRowsSpec(report.Period.Month), cancellationToken);
        var replaced = month is not null;
        if (month is null)
        {
            var created = StockMonth.Create(report.Period, fileName, report.Rows, report.Skipped.Count, now);
            if (created.IsFailure)
                return created.Error!;
            month = created.Value;
            await months.AddAsync(month, cancellationToken);
        }
        else
        {
            var changed = month.Replace(report.Period, fileName, report.Rows, report.Skipped.Count, now);
            if (changed.IsFailure)
                return changed.Error!;
        }

        await months.SaveChangesAsync(cancellationToken);
        return new StockUploadMonth(month.Month, month.PeriodFrom, month.PeriodTo, month.IsPartial, replaced,
            month.Rows.Count, report.Rows.Count(row => row.IsNegative));
    }
}
