using System.Globalization;
using ClosedXML.Excel;
using Reports.Application.Abstractions.Files;
using Reports.Domain.SalesMonths;

namespace Reports.Infrastructure.Integrations.Excel;

/// <summary>
/// Reads columns A–F of every used row of the first worksheet (spec reports/001 R-1). Number cells become invariant
/// text, so «1453.5» and the 1C text «1'453.50 USD .» go through the same parser.
/// </summary>
public sealed class ClosedXmlSalesReportReader : ISalesReportReader
{
    private const int Columns = 6;

    public Result<IReadOnlyList<SalesReportRow>> Read(Stream content)
    {
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(content);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // ClosedXML has no single exception type for a file that is not a workbook (zip, XML, or format errors).
            return Result<IReadOnlyList<SalesReportRow>>.Invalid(new ValidationError(SalesMonthErrors.FileField,
                "Це не файл Excel (.xlsx). Збережіть звіт з 1С або вкладку таблиці у форматі .xlsx.", null,
                ValidationSeverity.Error));
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.FirstOrDefault();
            var rows = new List<SalesReportRow>();
            var lastRow = sheet?.LastRowUsed()?.RowNumber() ?? 0;
            for (var row = 1; row <= lastRow; row++)
            {
                var cells = Enumerable.Range(1, Columns).Select(column => Text(sheet!.Cell(row, column))).ToArray();
                if (cells.Any(cell => cell.Length > 0))
                    rows.Add(new SalesReportRow(row, cells));
            }

            return Result.Success<IReadOnlyList<SalesReportRow>>(rows);
        }
    }

    private static string Text(IXLCell cell) => cell.DataType == XLDataType.Number
        ? cell.GetDouble().ToString(CultureInfo.InvariantCulture)
        : cell.GetFormattedString();
}
