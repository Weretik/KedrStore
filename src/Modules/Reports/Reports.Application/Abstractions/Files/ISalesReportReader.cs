namespace Reports.Application.Abstractions.Files;

/// <summary>Reads the cells of the first worksheet of a sales report file (spec reports/001 R-1).</summary>
public interface ISalesReportReader
{
    /// <summary>Every used row with its cells as text, or an invalid result when the file is not a workbook.</summary>
    Result<IReadOnlyList<SalesReportRow>> Read(Stream content);
}
