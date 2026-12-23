using Catalog.Application.Abstractions.Files;
using Catalog.Infrastructure.Integrations.Excel;
using ClosedXML.Excel;

namespace IntegrationTests.Catalog.ProductExport;

/// <summary>Spec catalog/015 PE-01, PE-05, PE-06: the workbook the owner downloads.</summary>
public sealed class ProductExportWriterTests
{
    private readonly ClosedXmlProductExportWriter _writer = new();

    [Fact]
    public void Write_PutsFiveColumns_WithYesAndNo_AndAFilterInTheHeader()
    {
        using var workbook = Open(new ProductExportRow(731, "Замок 731", true, false, true));
        var sheet = workbook.Worksheet(1);

        Assert.Equal(["ID", "Назва", "На сайті", "Новинка", "Акція"], Texts(sheet, 1));
        Assert.Equal(["731", "Замок 731", "Так", "Ні", "Так"], Texts(sheet, 2));
        Assert.Equal(XLDataType.Number, sheet.Cell("A2").DataType);
        Assert.Equal("A1:E2", sheet.AutoFilter.Range.RangeAddress.ToString());
        Assert.Equal(1, sheet.SheetView.SplitRow);
    }

    [Fact]
    public void Write_KeepsANameThatLooksLikeAFormulaAsText_SC05()
    {
        using var workbook = Open(new ProductExportRow(1, "=1+1", false, false, false));
        var cell = workbook.Worksheet(1).Cell("B2");

        Assert.False(cell.HasFormula);
        Assert.Equal("=1+1", cell.GetString());
    }

    [Fact]
    public void Write_WithoutProducts_GivesTheHeaderOnly_PE06()
    {
        using var workbook = Open();

        Assert.Equal(1, workbook.Worksheet(1).LastRowUsed()!.RowNumber());
    }

    private XLWorkbook Open(params ProductExportRow[] rows) => new(new MemoryStream(_writer.Write(rows)));

    private static string[] Texts(IXLWorksheet sheet, int row) =>
        [.. Enumerable.Range(1, sheet.LastColumnUsed()!.ColumnNumber()).Select(column => sheet.Cell(row, column).GetString())];
}
