namespace Reports.Application.Abstractions.Files;

/// <summary>
/// One worksheet row: its number (from 1) and the text of columns A to F. A number cell comes as invariant text
/// («1453.5»); an empty cell is an empty string.
/// </summary>
public sealed record SalesReportRow(int Number, IReadOnlyList<string> Cells)
{
    public string Cell(int index) => index < Cells.Count ? Cells[index] ?? string.Empty : string.Empty;
}
