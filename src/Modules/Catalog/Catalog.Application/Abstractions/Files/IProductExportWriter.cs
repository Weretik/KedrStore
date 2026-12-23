namespace Catalog.Application.Abstractions.Files;

/// <summary>Builds the Excel file of the product export (spec catalog/015 PE-01, PE-05).</summary>
public interface IProductExportWriter
{
    /// <summary>The bytes of an .xlsx workbook with a header row and the given products in their order.</summary>
    byte[] Write(IReadOnlyList<ProductExportRow> products);
}
