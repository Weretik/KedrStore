using Sales.Application.Abstractions.Workspace.Pricing;

namespace Sales.Application.Abstractions.Workspace.Drafts;

public sealed record WorkspaceDraftInput(string Title, string? Note, string CounterpartyId, IReadOnlyList<WorkspaceInputLine> Lines);
public sealed record WorkspaceDraftListItem(long DraftId, string Title, string CounterpartyId, string CounterpartyName, DateTimeOffset UpdatedAtUtc, int LineCount);
/// <param name="Currency">«UAH» or «USD» of the line's price; null when the draft can no longer be priced.</param>
public sealed record WorkspaceDraftQuotedLine(string ProductId, string? ProductName, int Quantity, decimal? UnitPrice, decimal? LineAmount,
    decimal PriceAdjustment, decimal? BaseUnitPrice, string? Currency);
/// <param name="TotalAmount">Legacy for the mobile app: the total of the hryvnia lines only; null when unpriced. Use <paramref name="Totals"/>.</param>
/// <param name="Totals">One total per currency present, hryvnias first (spec sales/010 R-07); empty when unpriced.</param>
public sealed record WorkspaceDraftDetail(long DraftId, string Version, string Title, string? Note, string CounterpartyId, string CounterpartyName, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, IReadOnlyList<WorkspaceDraftQuotedLine> Lines, decimal? TotalAmount, string PricingStatus, string? PricingErrorCode,
    IReadOnlyList<WorkspaceCurrencyTotal> Totals);
