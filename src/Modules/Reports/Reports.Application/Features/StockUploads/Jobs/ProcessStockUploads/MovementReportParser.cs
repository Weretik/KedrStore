using System.Globalization;
using System.Text.RegularExpressions;
using Reports.Application.Abstractions.Files;
using Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

namespace Reports.Application.Features.StockUploads.Jobs.ProcessStockUploads;

/// <summary>What one tab of the movement report holds: its period, its product rows and the rows it skipped.</summary>
/// <param name="Skipped">S-1: rows that could not be read, «Рядок N: …»; the rest is stored.</param>
public sealed record ParsedMovementReport(ReportPeriod Period, IReadOnlyList<StockRowData> Rows,
    IReadOnlyList<string> Skipped);

/// <summary>
/// Reads one tab of the 1C 7.7 report «Ведомость по товарам» (spec reports/003 S-1): the period `dd.mm.yy - dd.mm.yy`
/// from the tab name or the first rows, the header «Товар/Склад/Документ | Код | …», then group headers (a row with one
/// filled cell) and product rows (name, code, start, in, out, end) up to «Итого». An empty number is 0.
/// </summary>
public static partial class MovementReportParser
{
    private const int NameColumn = 0;
    private const int CodeColumn = 1;
    private const int FirstNumberColumn = 2;
    private const int PeriodRows = 3;

    public static Result<ParsedMovementReport> Parse(string? tabName, IReadOnlyList<ReportRow> rows)
    {
        if (FindPeriod(tabName, rows) is not { } dates)
            return Invalid("Немає періоду «01.07.26 - 31.07.26» ні в назві вкладки, ні в перших рядках.");
        var period = ReportPeriod.Create(dates.From, dates.To);
        if (period.IsFailure)
            return period.Error!.ToResult<ParsedMovementReport>();

        var header = rows.FirstOrDefault(row =>
            row.Cell(NameColumn).TrimStart().StartsWith("Товар", StringComparison.OrdinalIgnoreCase) &&
            row.Cell(CodeColumn).Trim().StartsWith("Код", StringComparison.OrdinalIgnoreCase));
        if (header is null)
            return Invalid("У файлі немає рядка заголовка «Товар/Склад/Документ | Код | …».");

        var products = new List<StockRowData>();
        var skipped = new List<string>();
        string? group = null;
        foreach (var row in rows.Where(row => row.Number > header.Number))
        {
            var filled = Enumerable.Range(0, 6).Count(column => row.Cell(column).Trim().Length > 0);
            if (filled == 0)
                continue;
            var name = row.Cell(NameColumn).Trim();
            if (name.StartsWith("Итого", StringComparison.OrdinalIgnoreCase))
                break;
            if (filled == 1 && name.Length > 0)
            {
                group = name;
                continue;
            }

            switch (ReadRow(row, name, group))
            {
                case (StockRowData product, _):
                    products.Add(product);
                    break;
                case (null, string problem):
                    skipped.Add(problem);
                    break;
            }
        }

        if (products.Count == 0 && skipped.Count == 0)
            return Invalid("У звіті руху товарів немає жодного рядка товару.");
        if (products.Count == 0)
            return Invalid($"Жодного рядка товару не вдалося прочитати. {skipped[0]}");
        return Result.Success(new ParsedMovementReport(period.Value, products, skipped));
    }

    private static (StockRowData? Row, string? Problem) ReadRow(ReportRow row, string name, string? group)
    {
        if (name.Length == 0)
            return (null, $"Рядок {row.Number}: немає назви товару.");
        var codeText = row.Cell(CodeColumn).Trim();
        if (codeText.Length == 0)
            return (null, $"Рядок {row.Number}: «{name}» без коду.");
        var code = StockCode.Create(codeText);
        if (code.IsFailure)
            return (null, $"Рядок {row.Number}: {code.Error!.Message}");

        var numbers = new decimal[4];
        for (var index = 0; index < numbers.Length; index++)
        {
            var text = row.Cell(FirstNumberColumn + index);
            if (SalesReportParser.IsEmptyNumber(text))
                continue;
            if (!SalesReportParser.TryParseNumber(text, out numbers[index], out _))
                return (null, $"Рядок {row.Number}: не вдалося прочитати число «{text.Trim()}» товару «{name}».");
        }

        return (new StockRowData(code.Value, name, group, numbers[0], numbers[1], numbers[2], numbers[3]), null);
    }

    private static (DateOnly From, DateOnly To)? FindPeriod(string? tabName, IReadOnlyList<ReportRow> rows)
    {
        IEnumerable<string> texts = [tabName ?? string.Empty, .. rows.Take(PeriodRows).SelectMany(row => row.Cells)];
        foreach (var text in texts)
        {
            var match = DashPeriod().Match(text ?? string.Empty);
            if (!match.Success)
                match = WordsPeriod().Match(text ?? string.Empty);
            if (match.Success && TryDate(match.Groups["from"].Value, out var from)
                              && TryDate(match.Groups["to"].Value, out var to))
                return (from, to);
        }

        return null;
    }

    private static bool TryDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text, ["dd.MM.yy", "dd.MM.yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None,
            out date);

    private static Result<ParsedMovementReport> Invalid(string message) =>
        Result<ParsedMovementReport>.Invalid(new ValidationError(UploadErrors.FileField, message, null,
            ValidationSeverity.Error));

    [GeneratedRegex(@"(?<from>\d{2}\.\d{2}\.\d{2,4})\s*-\s*(?<to>\d{2}\.\d{2}\.\d{2,4})")]
    private static partial Regex DashPeriod();

    [GeneratedRegex(@"с\s+(?<from>\d{2}\.\d{2}\.\d{2,4})\s+по\s+(?<to>\d{2}\.\d{2}\.\d{2,4})", RegexOptions.IgnoreCase)]
    private static partial Regex WordsPeriod();
}
