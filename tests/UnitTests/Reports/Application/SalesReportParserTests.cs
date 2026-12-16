using Reports.Application.Abstractions.Files;
using Reports.Application.Features.SalesUploads.Jobs.ProcessSalesUploads;

namespace UnitTests.Reports.Application;

/// <summary>Spec reports/001 R-1…R-3 on rows copied from the «Sale Kedr» spreadsheet (December 2026 tab).</summary>
public sealed class SalesReportParserTests
{
    [Theory]
    [InlineData("1'453.50 USD    .", 1453.50, "USD")]
    [InlineData("39.64 USD.", 39.64, "USD")]
    [InlineData("400.000    .", 400, "UAH")]
    [InlineData("4.000.", 4, "UAH")]
    [InlineData("-2.000    .", -2, "UAH")]
    [InlineData("1 250,75 грн", 1250.75, "UAH")]
    [InlineData("1453.5", 1453.5, "UAH")]
    public void Number_DropsApostrophesSpacesAndTrailingDot(string text, decimal expected, string currency)
    {
        Assert.True(SalesReportParser.TryParseNumber(text, out var value, out var code));
        Assert.Equal(expected, value);
        Assert.Equal(currency, code.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12 EUR")]
    [InlineData("abc")]
    public void Number_RefusesTextWithoutNumberOrUnknownCurrency(string text) =>
        Assert.False(SalesReportParser.TryParseNumber(text, out _, out _));

    [Fact]
    public void Report_ReadsBuyersAndTheirProducts_UpToTotal()
    {
        var parsed = SalesReportParser.Parse(Rows(
            ["За период с 01.12.26 по 16.12.26"],
            ["По управленческому учету. По товарам из группы \"KEDR\"."],
            ["Покупатель\\Товар", "Колич.", "Оборот", "Доход с НДС", "Доход %", "Оплачено"],
            ["Медведь Илья Иванович", "4.000.", "39.64 USD.", "0", "0", "0"],
            ["CLASS  Корпус замка 2800 CP (тех. пакування) (шт.)", "1.000    .", "2.13 USD    .", "0", "0"],
            ["CLASS Замок врізний з ручками 1423(А) NI (шт.)", "1.000    .", "10.20 USD    .", "0", "0"],
            ["***КИРОВОГРАД Шеремета Александр", "554.000.", "2'325.25 USD.", "0", "0", "0"],
            ["CLASS  100 заскочка (KEVLAR) BL (black mat) (шт.)", "21.000    .", "19.95 USD    .", "0", "0"],
            [],
            ["Итого:", "559.000.", "2'364.89 USD.", "0", "0", "0"],
            ["Ignored after total (шт.)", "1.000    .", "1 USD", "", ""]));

        Assert.True(parsed.IsSuccess, string.Join("; ", parsed.ValidationErrors.Select(error => error.ErrorMessage)));
        var report = parsed.Value;
        Assert.Equal(new DateOnly(2026, 12, 1), report.Period.From);
        Assert.Equal(new DateOnly(2026, 12, 16), report.Period.To);
        Assert.Equal(3, report.Lines.Count);
        var last = report.Lines[^1];
        Assert.Equal("***КИРОВОГРАД Шеремета Александр", last.Buyer.Text);
        Assert.Equal(21m, last.Quantity);
        Assert.Equal(19.95m, last.Turnover);
        Assert.Equal("USD", last.Currency.Value);
        Assert.Equal("Медведь Илья Иванович", report.Lines[0].Buyer.Text);
    }

    [Fact]
    public void Report_WithoutPeriod_IsRefused() =>
        AssertRefused(Rows(["Покупатель\\Товар"], ["Покупець", "1", "1", "0", "0", "0"], ["Товар", "1", "1"]),
            "періоду");

    [Fact]
    public void Report_PeriodOverTwoMonths_IsRefused() =>
        AssertRefused(Rows(["За период с 20.11.26 по 05.12.26"], ["Покупатель\\Товар"],
            ["Покупець", "1", "1", "0", "0", "0"], ["Товар", "1", "1"]), "один місяць");

    [Fact]
    public void Report_ProductBeforeBuyer_IsRefused() =>
        AssertRefused(Rows(["За период с 01.11.26 по 30.11.26"], ["Покупатель\\Товар"], ["Товар (шт.)", "1", "1"]),
            "до першого покупця");

    [Fact]
    public void Report_RowWithoutSale_IsLeftOut_AndAnUnreadableRowIsSkippedWithItsNumber()
    {
        // Real December row: 1C writes a product without sales as «.» in both number columns.
        var parsed = SalesReportParser.Parse(Rows(["За период с 01.12.26 по 16.12.26"], ["Покупатель\\Товар"],
            ["Покупець", "1", "1", "0", "0", "0"],
            ["CLASS Корпус замка ЗВ-7-72/55 SN (шт.)", ".", ".", "0", "0"],
            ["Товар (шт.)", "багато", "1"],
            ["Інший товар (шт.)", "2.000    .", "4 USD", "0", "0"]));

        Assert.True(parsed.IsSuccess);
        var line = Assert.Single(parsed.Value.Lines);
        Assert.Equal(2m, line.Quantity);
        Assert.Contains("Рядок 5", Assert.Single(parsed.Value.Skipped));
    }

    [Fact]
    public void Report_WithOnlyUnreadableRows_IsRefused() =>
        AssertRefused(Rows(["За период с 01.11.26 по 30.11.26"], ["Покупатель\\Товар"],
            ["Покупець", "1", "1", "0", "0", "0"], ["Товар (шт.)", "багато", "1"]), "Рядок 4");

    [Theory]
    [InlineData(".")]
    [InlineData("  .  ")]
    [InlineData("")]
    [InlineData("-")]
    public void EmptyNumber_IsDotOrNothing(string text) => Assert.True(SalesReportParser.IsEmptyNumber(text));

    [Fact]
    public void Report_WithoutProducts_IsRefused() =>
        AssertRefused(Rows(["За период с 01.11.26 по 30.11.26"], ["Покупатель\\Товар"],
            ["Покупець", "1", "1", "0", "0", "0"]), "жодного рядка");

    private static void AssertRefused(IReadOnlyList<SalesReportRow> rows, string reason)
    {
        var parsed = SalesReportParser.Parse(rows);
        Assert.False(parsed.IsSuccess);
        Assert.Contains(reason, Assert.Single(parsed.ValidationErrors).ErrorMessage);
    }

    private static IReadOnlyList<SalesReportRow> Rows(params string[][] rows) =>
        rows.Select((cells, index) => new SalesReportRow(index + 1, cells)).ToList();
}
