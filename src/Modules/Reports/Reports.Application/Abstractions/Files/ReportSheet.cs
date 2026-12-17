namespace Reports.Application.Abstractions.Files;

/// <summary>One worksheet of the file: its tab name and its used rows; a tab per month (spec reports/001 R-1, reports/003 S-1).</summary>
public sealed record ReportSheet(string Name, IReadOnlyList<ReportRow> Rows);
