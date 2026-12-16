using System.Globalization;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Reports.Application.Abstractions.Files;
using Reports.Domain.SalesMonths;

namespace Reports.Infrastructure.Integrations.Excel;

/// <summary>
/// Reads columns A–F of every used row of every worksheet (spec reports/001 R-1). It streams the sheets with the
/// Open XML SDK (which ClosedXML ships) instead of loading the whole workbook, so a year of 1C reports, over a hundred
/// thousand rows, stays within the API's memory. Number cells become invariant text, so «1453.5» and the 1C text
/// «1'453.50 USD .» go through the same parser.
/// </summary>
public sealed class OpenXmlSalesReportReader : ISalesReportReader
{
    private const int Columns = 6;

    public Result<IReadOnlyList<SalesReportSheet>> Read(Stream content)
    {
        try
        {
            using var document = SpreadsheetDocument.Open(content, false);
            var workbook = document.WorkbookPart ?? throw new InvalidDataException("No workbook part.");
            var shared = SharedStrings(workbook);
            var sheets = workbook.Workbook.Sheets?.Elements<Sheet>()
                .Select(sheet => new SalesReportSheet(sheet.Name?.Value ?? string.Empty,
                    Rows((WorksheetPart)workbook.GetPartById(sheet.Id!.Value!), shared)))
                .ToList() ?? [];
            return Result.Success<IReadOnlyList<SalesReportSheet>>(sheets);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The SDK has no single exception type for a file that is not a workbook (zip, XML, or package errors).
            return Result<IReadOnlyList<SalesReportSheet>>.Invalid(new ValidationError(SalesMonthErrors.FileField,
                "Це не файл Excel (.xlsx). Збережіть звіт з 1С або таблицю у форматі .xlsx.", null,
                ValidationSeverity.Error));
        }
    }

    /// <summary>The shared string table, read as a stream: rich text runs are joined, like Excel shows them.</summary>
    private static List<string> SharedStrings(WorkbookPart workbook)
    {
        var strings = new List<string>();
        if (workbook.SharedStringTablePart is not { } part)
            return strings;
        using var reader = OpenXmlReader.Create(part);
        var text = new StringBuilder();
        var inPhonetic = false;
        while (reader.Read())
        {
            var type = reader.ElementType;
            if (type == typeof(SharedStringItem))
            {
                if (reader.IsStartElement)
                    text.Clear();
                else
                    strings.Add(text.ToString());
            }
            else if (type == typeof(PhoneticRun))
                inPhonetic = reader.IsStartElement;
            else if (type == typeof(Text) && reader.IsStartElement && !inPhonetic)
                text.Append(reader.GetText());
        }

        return strings;
    }

    /// <summary>The rows of one sheet, read element by element without building the sheet's XML tree.</summary>
    private static List<SalesReportRow> Rows(WorksheetPart part, IReadOnlyList<string> shared)
    {
        var rows = new List<SalesReportRow>();
        using var reader = OpenXmlReader.Create(part);
        string[]? cells = null;
        var rowNumber = 0;
        var column = -1;
        string? cellType = null;
        while (reader.Read())
        {
            var type = reader.ElementType;
            if (type == typeof(Row))
            {
                if (reader.IsStartElement)
                {
                    cells = new string[Columns];
                    Array.Fill(cells, string.Empty);
                    rowNumber = uint.TryParse(Attribute(reader, "r"), out var number) ? (int)number : rowNumber + 1;
                }
                else if (cells is not null && cells.Any(cell => cell.Length > 0))
                    rows.Add(new SalesReportRow(rowNumber, cells));
            }
            else if (type == typeof(Cell) && reader.IsStartElement)
            {
                column = ColumnIndex(Attribute(reader, "r"));
                cellType = Attribute(reader, "t");
            }
            else if (cells is not null && column is >= 0 and < Columns && reader.IsStartElement)
            {
                if (type == typeof(CellValue))
                    cells[column] = Text(reader.GetText(), cellType, shared);
                else if (type == typeof(Text) && cellType == "inlineStr")
                    cells[column] += reader.GetText();
            }
        }

        return rows;
    }

    private static string? Attribute(OpenXmlReader reader, string name) =>
        reader.Attributes.FirstOrDefault(attribute => attribute.LocalName == name).Value;

    private static string Text(string value, string? cellType, IReadOnlyList<string> shared) => cellType switch
    {
        "s" => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var index)
               && index < shared.Count ? shared[index] : string.Empty,
        null or "n" => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number.ToString(CultureInfo.InvariantCulture)
            : value,
        _ => value,
    };

    /// <summary>«C12» → 2; a cell without a reference is ignored.</summary>
    private static int ColumnIndex(string? reference)
    {
        if (string.IsNullOrEmpty(reference))
            return -1;
        var index = 0;
        foreach (var letter in reference.TakeWhile(char.IsLetter))
            index = index * 26 + (char.ToUpperInvariant(letter) - 'A' + 1);
        return index - 1;
    }
}
