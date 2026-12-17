namespace Reports.Application.Abstractions.Files;

/// <summary>Reads the cells of every worksheet of a 1C report file: sales (spec reports/001 R-1) or movement (reports/003 S-1).</summary>
public interface IReportFileReader
{
    /// <summary>Every worksheet with its used rows as text, or an invalid result when the file is not a workbook.</summary>
    Result<IReadOnlyList<ReportSheet>> Read(Stream content);
}
