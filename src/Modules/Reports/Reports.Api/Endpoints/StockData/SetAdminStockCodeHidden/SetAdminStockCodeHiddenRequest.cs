namespace Reports.Api.Endpoints.StockData.SetAdminStockCodeHidden;

/// <param name="Hidden">True marks the code «Не потрібен»; false unmarks it.</param>
public sealed record SetAdminStockCodeHiddenRequest(bool? Hidden);
