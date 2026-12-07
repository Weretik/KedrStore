namespace Sales.Application.Abstractions.Workspace;

/// <param name="PriceAdjustment">Per-unit discount (negative) or markup (positive) in the line's currency (₴ or $); 0 keeps the customer price.</param>
public sealed record WorkspaceInputLine(string ProductId, int Quantity, decimal PriceAdjustment = 0m);
