using Reports.Application.Abstractions.Files;
using Reports.Application.Features.NameLinks.Shared;

namespace Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;

/// <summary>
/// Reads every tab of the file as one month, creates each month or replaces its lines, links the new names, and saves
/// it all at once (spec reports/001 R-1…R-4, R-7). An empty tab is skipped; a tab that is not a report refuses the file.
/// </summary>
public sealed class UploadSalesMonthHandler(
    IReportsRepository<SalesMonth> months,
    ISalesReportReader reader,
    AutoLinker linker,
    TimeProvider clock)
    : ICommandHandler<UploadSalesMonthCommand, Result<UploadSalesMonthResponse>>
{
    public const string BusyMessage = "Цей місяць саме завантажується. Спробуйте ще раз за хвилину.";
    private const int MaxSkippedExamples = 20;

    public async ValueTask<Result<UploadSalesMonthResponse>> Handle(UploadSalesMonthCommand command,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<SalesReportSheet> sheets;
        await using (var content = command.File.OpenReadStream())
        {
            var read = reader.Read(content);
            if (!read.IsSuccess)
                return Result<UploadSalesMonthResponse>.Invalid(read.ValidationErrors.ToArray());
            sheets = read.Value;
        }

        var parsed = ParseTabs(sheets);
        if (!parsed.IsSuccess)
            return Result<UploadSalesMonthResponse>.Invalid(parsed.ValidationErrors.ToArray());
        var reports = parsed.Value.Select(tab => tab.Report).ToList();
        var skipped = parsed.Value
            .SelectMany(tab => tab.Report.Skipped.Select(problem => tab.Name is null ? problem : $"Вкладка «{tab.Name}»: {problem}"))
            .ToList();

        var now = clock.GetUtcNow();
        var stored = (await months.ListAsync(
                new SalesMonthsWithLinesSpec(reports.Select(report => report.Period.Month).ToList()), cancellationToken))
            .ToDictionary(month => month.Month);
        var uploaded = new List<SalesMonth>();
        foreach (var report in reports)
        {
            if (stored.GetValueOrDefault(report.Period.Month) is { } month)
            {
                var replaced = month.Replace(report.Period, command.File.FileName, report.Lines, now);
                if (replaced.IsFailure)
                    return replaced.Error!.ToResult<UploadSalesMonthResponse>();
                uploaded.Add(month);
                continue;
            }

            var created = SalesMonth.Create(report.Period, command.File.FileName, report.Lines, now);
            if (created.IsFailure)
                return created.Error!.ToResult<UploadSalesMonthResponse>();
            await months.AddAsync(created.Value, cancellationToken);
            uploaded.Add(created.Value);
        }

        var lines = uploaded.SelectMany(month => month.Lines).ToList();
        var products = lines.Select(line => line.Product).DistinctBy(name => name.Key).ToList();
        var buyers = lines.Select(line => line.Buyer).DistinctBy(name => name.Key).ToList();
        var unlinkedProducts = await linker.LinkAsync(NameLinkKind.Product, products, now, cancellationToken);
        var unlinkedBuyers = await linker.LinkAsync(NameLinkKind.Buyer, buyers, now, cancellationToken);

        try
        {
            await months.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two uploads of one month at once: the unique month or link index, or the replaced lines, stop the second.
            return Result<UploadSalesMonthResponse>.Conflict(BusyMessage);
        }

        return Result.Success(new UploadSalesMonthResponse(
            uploaded.OrderBy(month => month.Month)
                .Select(month => new UploadedSalesMonth(month.Month, month.PeriodFrom, month.PeriodTo,
                    stored.ContainsKey(month.Month), month.Lines.Count))
                .ToList(),
            lines.Count, buyers.Count, products.Count, unlinkedProducts, unlinkedBuyers,
            skipped.Count, skipped.Take(MaxSkippedExamples).ToList()));
    }

    /// <summary>Each non-empty tab as one report; with several tabs an error names its tab; a month only once.</summary>
    private static Result<IReadOnlyList<ParsedTab>> ParseTabs(IReadOnlyList<SalesReportSheet> sheets)
    {
        var tabs = sheets.Where(sheet => sheet.Rows.Count > 0).ToList();
        if (tabs.Count == 0)
            return Invalid("Файл порожній: немає жодного аркуша зі звітом.");

        var reports = new List<ParsedTab>();
        foreach (var tab in tabs)
        {
            var parsed = SalesReportParser.Parse(tab.Rows);
            if (!parsed.IsSuccess)
                return tabs.Count == 1
                    ? Result<IReadOnlyList<ParsedTab>>.Invalid(parsed.ValidationErrors.ToArray())
                    : Invalid($"Вкладка «{tab.Name}»: {parsed.ValidationErrors.First().ErrorMessage}");
            if (reports.Any(report => report.Report.Period.Month == parsed.Value.Period.Month))
                return Invalid($"Місяць вкладки «{tab.Name}» є на двох вкладках. Залиште одну.");
            reports.Add(new ParsedTab(tabs.Count == 1 ? null : tab.Name, parsed.Value));
        }

        return Result.Success<IReadOnlyList<ParsedTab>>(reports);
    }

    private static Result<IReadOnlyList<ParsedTab>> Invalid(string message) =>
        Result<IReadOnlyList<ParsedTab>>.Invalid(new ValidationError(SalesMonthErrors.FileField, message, null,
            ValidationSeverity.Error));

    /// <summary>A parsed tab; the name only when the file has several, to prefix its skipped rows.</summary>
    private sealed record ParsedTab(string? Name, ParsedSalesReport Report);
}
