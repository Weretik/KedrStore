using Reports.Application.Abstractions.Files;
using Reports.Application.Features.StockUploads.Jobs.ProcessStockUploads;

namespace UnitTests.Reports.Application.Stock.Movement;

/// <summary>Spec reports/003 S-1: the 1C movement report «Ведомость по товарам».</summary>
public sealed class MovementReportParserTests
{
    [Fact]
    public void Parse_ReadsGroupsProductsAndEmptyNumbersAsZero_UpToTotal()
    {
        var result = MovementReportParser.Parse("01.11.26 - 30.11.26", Report(
            Cells("Ручки"),
            Cells("Ручка KEDR R01 SN (шт.)", "7319", "10", "5", "3", "12"),
            Cells("Ручка KEDR R02 CP (шт.)", "8311", "", "4", "", "4"),
            Cells("Петлі"),
            Cells("Петля 100*75 (шт.)", "00912", "-2", "0", "1", "-3"),
            Cells("Итого", "", "8", "9", "4", "13"),
            Cells("Після підсумку", "5555", "1", "1", "1", "1")));

        Assert.True(result.IsSuccess);
        var report = result.Value;
        Assert.Equal(new DateOnly(2026, 11, 1), report.Period.Month);
        Assert.True(report.Period.IsWholeMonth);
        Assert.Equal(3, report.Rows.Count);
        Assert.Equal(("7319", "Ручки", 10m, 5m, 3m, 12m),
            (report.Rows[0].Code.Value, report.Rows[0].Group, report.Rows[0].Start, report.Rows[0].In,
                report.Rows[0].Out, report.Rows[0].End));
        Assert.Equal((0m, 4m, 0m, 4m), (report.Rows[1].Start, report.Rows[1].In, report.Rows[1].Out, report.Rows[1].End));
        Assert.Equal(("912", "Петлі"), (report.Rows[2].Code.Value, report.Rows[2].Group));
        Assert.True(report.Rows[2].IsNegative);
        Assert.Empty(report.Skipped);
    }

    [Fact]
    public void Parse_TakesARunningPeriodFromTheFirstRows_WhenTheTabHasNone()
    {
        var rows = new List<ReportRow>
        {
            new(1, ["Ведомость по товарам за период 01.12.26 - 17.12.26"]),
            new(2, ["По управленческому учету"]),
        };
        rows.AddRange(Report(Cells("Ручка", "7319", "1", "1", "1", "1")).Skip(2)
            .Select((row, index) => row with { Number = index + 3 }));

        var result = MovementReportParser.Parse("TDSheet", rows);

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateOnly(2026, 12, 1), result.Value.Period.Month);
        Assert.Equal(new DateOnly(2026, 12, 17), result.Value.Period.To);
        Assert.False(result.Value.Period.IsWholeMonth);
    }

    [Fact]
    public void Parse_SkipsUnreadableRowsWithTheirNumber()
    {
        var result = MovementReportParser.Parse("01.11.26 - 30.11.26", Report(
            Cells("Ручка", "7319", "1", "1", "1", "1"),
            Cells("Без коду", "", "1", "1", "1", "1"),
            Cells("Код з літерою", "73A9", "1", "1", "1", "1"),
            Cells("Погане число", "8311", "abc", "1", "1", "1")));

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Rows);
        Assert.Equal(3, result.Value.Skipped.Count);
        Assert.StartsWith("Рядок 5:", result.Value.Skipped[0]);
        Assert.Contains("abc", result.Value.Skipped[2]);
    }

    [Fact]
    public void Parse_RefusesATabWithoutPeriodHeaderOrProducts()
    {
        Assert.False(MovementReportParser.Parse("Лист1", Report(Cells("Ручка", "7319", "1", "1", "1", "1"))).IsSuccess);
        Assert.False(MovementReportParser.Parse("01.11.26 - 30.11.26",
            [new ReportRow(1, ["Ручка", "7319", "1", "1", "1", "1"])]).IsSuccess);
        Assert.False(MovementReportParser.Parse("01.11.26 - 30.11.26", Report(Cells("Ручки"))).IsSuccess);
        Assert.False(MovementReportParser.Parse("01.11.26 - 05.12.26",
            Report(Cells("Ручка", "7319", "1", "1", "1", "1"))).IsSuccess);
    }

    [Fact]
    public void Tabs_RefuseTheWholeFile_WhenOneMonthIsOnTwoTabs_AndSortMonths()
    {
        var row = Cells("Ручка", "7319", "1", "1", "1", "1");
        var twice = MovementFileTabs.Parse([
            new ReportSheet("01.11.26 - 30.11.26", Report(row)),
            new ReportSheet("01.11.26 - 15.11.26", Report(row)),
        ]);
        var two = MovementFileTabs.Parse([
            new ReportSheet("01.12.26 - 17.12.26", Report(row)),
            new ReportSheet("01.11.26 - 30.11.26", Report(row, Cells("Без коду", "", "1"))),
        ]);

        Assert.False(twice.IsSuccess);
        Assert.Contains("01.11.26 - 15.11.26", twice.ValidationErrors.Single().ErrorMessage);
        Assert.True(two.IsSuccess);
        Assert.Equal([11, 12], two.Value.Select(tab => tab.Report.Period.Month.Month));
        Assert.StartsWith("Вкладка «01.11.26 - 30.11.26»: Рядок",
            MovementFileTabs.WithTab(two.Value, report => report.Skipped).Single());
    }

    [Fact]
    public void Parse_Reads2025Rows_WithHalfPieces_NegativeIncoming_AndTheUnitTwice()
    {
        var result = MovementReportParser.Parse("01.03.25 - 31.03.25", Report(
            Cells("KEDR"),
            Cells("Ручка KEDR R03 SN (шт.) (шт.)", "8202", "0.5", "-2", "-1", "-0.5")));

        Assert.True(result.IsSuccess);
        var row = Assert.Single(result.Value.Rows);
        Assert.Equal(new DateOnly(2025, 3, 1), result.Value.Period.Month);
        Assert.Equal((0.5m, -2m, -1m, -0.5m), (row.Start, row.In, row.Out, row.End));
        Assert.Empty(result.Value.Skipped);
    }

    private static string[] Cells(params string[] cells) => cells;

    /// <summary>The title and header rows of the 1C report, then <paramref name="body"/> from row 4.</summary>
    private static IReadOnlyList<ReportRow> Report(params string[][] body)
    {
        var rows = new List<ReportRow>
        {
            new(1, ["Ведомость по товарам"]),
            new(2, ["Одновременно по всем складам."]),
            new(3, ["Товар/Склад/Документ", "Код", "Начальный Остаток", "Приход", "Расход", "Конечный Остаток"]),
        };
        rows.AddRange(body.Select((cells, index) => new ReportRow(index + 4, cells)));
        return rows;
    }
}
