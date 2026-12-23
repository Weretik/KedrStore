using Catalog.Application.Abstractions.Files;
using ClosedXML.Excel;

namespace Catalog.Infrastructure.Integrations.Excel;

/// <summary>The product export workbook (spec catalog/015): ID, name and three «Так»/«Ні» marks.</summary>
public sealed class ClosedXmlProductExportWriter : IProductExportWriter
{
    // Fixed widths: fitting to the content needs fonts the server image does not have.
    private static readonly (string Title, double Width)[] Columns =
        [("ID", 12), ("Назва", 70), ("На сайті", 13), ("Новинка", 13), ("Акція", 13)];

    public byte[] Write(IReadOnlyList<ProductExportRow> products)
    {
        ArgumentNullException.ThrowIfNull(products);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Товари");
        for (var column = 0; column < Columns.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = Columns[column].Title;
            sheet.Column(column + 1).Width = Columns[column].Width;
        }

        for (var index = 0; index < products.Count; index++)
        {
            var product = products[index];
            var row = index + 2;
            sheet.Cell(row, 1).Value = product.Id;
            sheet.Cell(row, 2).Value = product.Name;
            sheet.Cell(row, 3).Value = YesNo(product.OnSite);
            sheet.Cell(row, 4).Value = YesNo(product.IsNew);
            sheet.Cell(row, 5).Value = YesNo(product.IsSale);
        }

        var header = sheet.Range(1, 1, 1, Columns.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F3E4");
        sheet.Range(1, 1, products.Count + 1, Columns.Length).SetAutoFilter();
        sheet.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string YesNo(bool value) => value ? "Так" : "Ні";
}
