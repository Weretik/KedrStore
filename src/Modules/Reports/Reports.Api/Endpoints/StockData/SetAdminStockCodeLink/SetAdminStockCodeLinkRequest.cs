namespace Reports.Api.Endpoints.StockData.SetAdminStockCodeLink;

/// <param name="Name">The product name as the sales report writes it.</param>
/// <param name="Code">The 1C code to link; empty with `notProduct` false removes the manual link.</param>
/// <param name="NotProduct">«Не товар»: the name sells under no code.</param>
public sealed record SetAdminStockCodeLinkRequest(string? Name, string? Code, bool? NotProduct);
