using Reports.Application.Abstractions.Files;

namespace Reports.Application.Features.StockUploads.Jobs.ProcessStockUploads;

/// <summary>A parsed movement tab; the name only when the file has several, to prefix its skipped rows.</summary>
public sealed record ParsedMovementTab(string? Name, ParsedMovementReport Report);

/// <summary>
/// S-1: every non-empty tab of the file as one month, oldest first. A tab that is not a report, or one month on two
/// tabs, refuses the whole file and names the tab, before any month is stored.
/// </summary>
public static class MovementFileTabs
{
    public static Result<IReadOnlyList<ParsedMovementTab>> Parse(IReadOnlyList<ReportSheet> sheets)
    {
        var tabs = sheets.Where(sheet => sheet.Rows.Count > 0).ToList();
        if (tabs.Count == 0)
            return Invalid("Файл порожній: немає жодного аркуша з рухом товарів.");

        var reports = new List<ParsedMovementTab>();
        foreach (var tab in tabs)
        {
            var parsed = MovementReportParser.Parse(tab.Name, tab.Rows);
            if (!parsed.IsSuccess)
                return tabs.Count == 1
                    ? Result<IReadOnlyList<ParsedMovementTab>>.Invalid(parsed.ValidationErrors.ToArray())
                    : Invalid($"Вкладка «{tab.Name}»: {parsed.ValidationErrors.First().ErrorMessage}");
            if (reports.Any(report => report.Report.Period.Month == parsed.Value.Period.Month))
                return Invalid($"Місяць вкладки «{tab.Name}» є на двох вкладках. Залиште одну.");
            reports.Add(new ParsedMovementTab(tabs.Count == 1 ? null : tab.Name, parsed.Value));
        }

        return Result.Success<IReadOnlyList<ParsedMovementTab>>(
            reports.OrderBy(tab => tab.Report.Period.Month).ToList());
    }

    /// <summary>Problems of every tab, «Вкладка «…»: …» with several tabs.</summary>
    public static IReadOnlyList<string> WithTab(IEnumerable<ParsedMovementTab> tabs,
        Func<ParsedMovementReport, IEnumerable<string>> problems) =>
        tabs.SelectMany(tab => problems(tab.Report).Select(problem =>
                tab.Name is null ? problem : $"Вкладка «{tab.Name}»: {problem}"))
            .ToList();

    private static Result<IReadOnlyList<ParsedMovementTab>> Invalid(string message) =>
        Result<IReadOnlyList<ParsedMovementTab>>.Invalid(new ValidationError(UploadErrors.FileField, message, null,
            ValidationSeverity.Error));
}
