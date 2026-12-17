namespace Reports.Application.Features.StockUploads.Queries.GetStockMonths;

/// <summary>A stored movement month (S-5).</summary>
/// <param name="NewCodes">Codes absent from every earlier stored month.</param>
/// <param name="NegativeExamples">Up to 20 rows with a negative start, in, out or end.</param>
/// <param name="Discrepancies">Codes whose «Расход» and sold quantity differ by at least 1 (S-15).</param>
/// <param name="StartMismatches">Codes whose start differs from the end of the calendar month before; null when that month is not stored.</param>
/// <param name="UploadedAt">When the month was stored or last replaced.</param>
public sealed record StockMonthDto(
    DateOnly Month,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    bool IsPartial,
    int Rows,
    int Codes,
    int NewCodes,
    int NegativeRows,
    IReadOnlyList<NegativeStockRowDto> NegativeExamples,
    int SkippedRows,
    decimal In,
    decimal Out,
    decimal End,
    int Discrepancies,
    int? StartMismatches,
    string SourceName,
    DateTimeOffset UploadedAt);

public sealed record NegativeStockRowDto(string Code, string Name, decimal Start, decimal In, decimal Out, decimal End);
