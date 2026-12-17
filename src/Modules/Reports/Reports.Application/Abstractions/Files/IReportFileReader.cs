namespace Reports.Application.Abstractions.Files;

/// <summary>Reads the cells of every worksheet of a sales report file (spec reports/001 R-1).</summary>
public interface ISalesReportReader
{
    /// <summary>Every worksheet with its used rows as text, or an invalid result when the file is not a workbook.</summary>
    Result<IReadOnlyList<SalesReportSheet>> Read(Stream content);
}
