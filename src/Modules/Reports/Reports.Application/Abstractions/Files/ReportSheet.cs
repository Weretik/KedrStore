namespace Reports.Application.Abstractions.Files;

/// <summary>One worksheet of the file: its tab name and its used rows; a tab per month (spec reports/001 R-1).</summary>
public sealed record SalesReportSheet(string Name, IReadOnlyList<SalesReportRow> Rows);
