using Sales.Application.Abstractions.Workspace.Pricing;

namespace Sales.Application.Abstractions.Workspace.Drafts;

public sealed record WorkspaceDraftInput(string Title, string? Note, string CounterpartyId, IReadOnlyList<WorkspaceInputLine> Lines);
public sealed record WorkspaceDraftListItem(long DraftId, string Title, string CounterpartyId, string CounterpartyName, DateTimeOffset UpdatedAtUtc, int LineCount);
/// <param name="Currency">«UAH» or «USD» of the line's price; null when the draft can no longer be priced.</param>
/// <param name="PriceTypeId">The customer's price type that priced the line; null when the draft can no longer be priced (spec sales/010 R-13).</param>
/// <param name="PriceTypeName">That price type's name; null when unpriced or while 1C has not sent the type.</param>
/// <param name="PriceTypeRuleCategoryId">The category of the customer's rule that chose the type; null for the default type or when unpriced.</param>
public sealed record WorkspaceDraftQuotedLine(string ProductId, string? ProductName, int Quantity, decimal? UnitPrice, decimal? LineAmount,
    decimal PriceAdjustment, decimal? BaseUnitPrice, string? Currency, int? PriceTypeId, string? PriceTypeName,
    int? PriceTypeRuleCategoryId);
/// <param name="TotalAmount">Legacy for the mobile app: the total of the hryvnia lines only; null when unpriced. Use <paramref name="Totals"/>.</param>
/// <param name="Totals">One total per currency present, hryvnias first (spec sales/010 R-07); empty when unpriced.</param>
public sealed record WorkspaceDraftDetail(long DraftId, string Version, string Title, string? Note, string CounterpartyId, string CounterpartyName, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, IReadOnlyList<WorkspaceDraftQuotedLine> Lines, decimal? TotalAmount, string PricingStatus, string? PricingErrorCode,
    IReadOnlyList<WorkspaceCurrencyTotal> Totals);
