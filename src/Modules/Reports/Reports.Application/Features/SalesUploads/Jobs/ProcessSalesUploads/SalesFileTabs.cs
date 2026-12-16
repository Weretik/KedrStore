using Reports.Application.Abstractions.Files;

namespace Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

/// <summary>A parsed tab; the name only when the file has several, to prefix its skipped rows.</summary>
public sealed record ParsedTab(string? Name, ParsedSalesReport Report);

/// <summary>
/// R-1: every non-empty tab of the file as one month, oldest first. A tab that is not a report, or one month on two
/// tabs, refuses the whole file and names the tab, before any month is stored.
/// </summary>
public static class SalesFileTabs
{
    public static Result<IReadOnlyList<ParsedTab>> Parse(IReadOnlyList<SalesReportSheet> sheets)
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

        return Result.Success<IReadOnlyList<ParsedTab>>(reports.OrderBy(tab => tab.Report.Period.Month).ToList());
    }

    /// <summary>The skipped rows of every tab (R-2), «Вкладка «…»: Рядок N: …» with several tabs.</summary>
    public static IReadOnlyList<string> Skipped(IEnumerable<ParsedTab> tabs) =>
        tabs.SelectMany(tab => tab.Report.Skipped.Select(problem => tab.Name is null ? problem : $"Вкладка «{tab.Name}»: {problem}"))
            .ToList();

    private static Result<IReadOnlyList<ParsedTab>> Invalid(string message) =>
        Result<IReadOnlyList<ParsedTab>>.Invalid(new ValidationError(SalesMonthErrors.FileField, message, null,
            ValidationSeverity.Error));
}
