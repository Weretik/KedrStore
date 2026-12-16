using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Reports.Application.Abstractions.Files;

namespace Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

/// <summary>What the report holds: its period and its product lines by buyer.</summary>
/// <param name="Skipped">R-2: product rows whose numbers could not be read, «Рядок N: …»; the rest is stored.</param>
public sealed record ParsedSalesReport(ReportPeriod Period, IReadOnlyList<SalesLineData> Lines,
    IReadOnlyList<string> Skipped);

/// <summary>
/// Reads the 1C report «Покупатель - Товар» from its rows (spec reports/001 R-1…R-3): the period in the first rows,
/// the header «Покупатель\Товар», then buyer rows (column F filled) each followed by its product rows (column F
/// empty), up to «Итого». Numbers come as 1C text such as «1'453.50 USD    .».
/// </summary>
public static partial class SalesReportParser
{
    private const int NameColumn = 0;
    private const int QuantityColumn = 1;
    private const int TurnoverColumn = 2;
    private const int BuyerMarkColumn = 5;
    private const int PeriodRows = 3;

    public static Result<ParsedSalesReport> Parse(IReadOnlyList<SalesReportRow> rows)
    {
        if (FindPeriod(rows) is not { } dates)
            return Invalid("У перших рядках файлу немає періоду «За период с … по …».");
        var period = ReportPeriod.Create(dates.From, dates.To);
        if (period.IsFailure)
            return period.Error!.ToResult<ParsedSalesReport>();

        var header = rows.FirstOrDefault(row =>
            row.Cell(NameColumn).TrimStart().StartsWith("Покупатель", StringComparison.OrdinalIgnoreCase));
        if (header is null)
            return Invalid("У файлі немає рядка заголовка «Покупатель\\Товар».");

        var lines = new List<SalesLineData>();
        var skipped = new List<string>();
        ReportName? buyer = null;
        foreach (var row in rows.Where(row => row.Number > header.Number))
        {
            var name = row.Cell(NameColumn).Trim();
            if (name.Length == 0)
                continue;
            if (name.StartsWith("Итого", StringComparison.OrdinalIgnoreCase))
                break;

            if (row.Cell(BuyerMarkColumn).Trim().Length > 0)
            {
                var buyerName = ReportName.Create(name);
                if (buyerName.IsFailure)
                    return Invalid($"Рядок {row.Number}: {buyerName.Error!.Message}");
                buyer = buyerName.Value;
                continue;
            }

            if (buyer is not { } owner)
                return Invalid($"Рядок {row.Number}: товар «{name}» стоїть до першого покупця.");
            var product = ReportName.Create(name);
            if (product.IsFailure)
                return Invalid($"Рядок {row.Number}: {product.Error!.Message}");
            switch (ReadLine(row, owner, product.Value))
            {
                case (SalesLineData line, _):
                    lines.Add(line);
                    break;
                case (null, string problem):
                    skipped.Add(problem);
                    break;
            }
        }

        if (lines.Count == 0 && skipped.Count == 0)
            return Invalid("У звіті немає жодного рядка товару.");
        if (lines.Count == 0)
            return Invalid($"Жодного рядка товару не вдалося прочитати. {skipped[0]}");
        return Result.Success(new ParsedSalesReport(period.Value, lines, skipped));
    }

    /// <summary>
    /// R-2: a 1C number such as «1'453.50 USD    .», «400.000    .» or «-2.000.», or a number cell. The letters give
    /// the currency: none or «грн» is hryvnias, «USD» dollars; other letters are no number.
    /// </summary>
    public static bool TryParseNumber(string? text, out decimal value, out CurrencyCode currency)
    {
        value = 0m;
        currency = CurrencyCode.Uah;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var digits = new StringBuilder();
        var letters = new StringBuilder();
        foreach (var symbol in text)
        {
            if (char.IsLetter(symbol))
                letters.Append(symbol);
            else if (char.IsDigit(symbol) || symbol is '.' or ',' or '-')
                digits.Append(symbol);
        }

        var number = digits.ToString().TrimEnd('.');
        if (!number.Contains('.'))
            number = number.Replace(',', '.');
        else
            number = number.Replace(",", string.Empty);
        if (!decimal.TryParse(number, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out value))
            return false;

        switch (letters.ToString().ToUpperInvariant())
        {
            case "":
            case "ГРН":
            case "UAH":
                currency = CurrencyCode.Uah;
                return true;
            case "USD":
                currency = CurrencyCode.Usd;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// R-2: the line of a product row; none for a row 1C writes without a sale (quantity and turnover «.» or empty),
    /// a problem text for a number that cannot be read, so that one row does not stop the upload.
    /// </summary>
    private static (SalesLineData? Line, string? Problem) ReadLine(SalesReportRow row, ReportName buyer,
        ReportName product)
    {
        var quantityText = row.Cell(QuantityColumn);
        var turnoverText = row.Cell(TurnoverColumn);
        if (IsEmptyNumber(quantityText) && IsEmptyNumber(turnoverText))
            return (null, null);

        var quantity = 0m;
        if (!IsEmptyNumber(quantityText) && !TryParseNumber(quantityText, out quantity, out _))
            return (null, $"Рядок {row.Number}: не вдалося прочитати кількість «{quantityText.Trim()}».");

        var turnover = 0m;
        var currency = CurrencyCode.Uah;
        if (!IsEmptyNumber(turnoverText) && !TryParseNumber(turnoverText, out turnover, out currency))
            return (null, $"Рядок {row.Number}: не вдалося прочитати оборот «{turnoverText.Trim()}».");

        return (new SalesLineData(buyer, product, quantity, turnover, currency), null);
    }

    /// <summary>R-2: 1C writes a month without that number as «.» (or leaves the cell empty): no digit, no letter.</summary>
    public static bool IsEmptyNumber(string? text) =>
        string.IsNullOrWhiteSpace(text) || !text.Any(symbol => char.IsLetterOrDigit(symbol));

    private static (DateOnly From, DateOnly To)? FindPeriod(IReadOnlyList<SalesReportRow> rows)
    {
        foreach (var cell in rows.Take(PeriodRows).SelectMany(row => row.Cells))
        {
            var match = PeriodPattern().Match(cell ?? string.Empty);
            if (match.Success && TryDate(match.Groups["from"].Value, out var from)
                              && TryDate(match.Groups["to"].Value, out var to))
                return (from, to);
        }

        return null;
    }

    private static bool TryDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text, ["dd.MM.yy", "dd.MM.yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None,
            out date);

    private static Result<ParsedSalesReport> Invalid(string message) =>
        Result<ParsedSalesReport>.Invalid(new ValidationError(SalesMonthErrors.FileField, message, null,
            ValidationSeverity.Error));


    [GeneratedRegex(@"с\s+(?<from>\d{2}\.\d{2}\.\d{2,4})\s+по\s+(?<to>\d{2}\.\d{2}\.\d{2,4})", RegexOptions.IgnoreCase)]
    private static partial Regex PeriodPattern();
}
