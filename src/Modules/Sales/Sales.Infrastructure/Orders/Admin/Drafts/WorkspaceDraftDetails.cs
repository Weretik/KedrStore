using Sales.Application.Abstractions.Orders;
using Sales.Application.Abstractions.Workspace.Drafts;
using Sales.Application.Abstractions.Workspace;
using Sales.Application.Abstractions.Workspace.Pricing;

namespace Sales.Infrastructure.Orders;

internal sealed class WorkspaceDraftDetails(SalesDbContext db, AdminWorkspacePricing pricing)
{
    internal async Task<WorkspaceDraftDetail> ToDraftDetailAsync(OrderDraft draft, CancellationToken ct)
    {
        var customer = await db.Counterparties.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == draft.CounterpartyId).Select(x => x.Name).SingleAsync(ct);
        var quote = await pricing.QuoteAsync(new WorkspaceQuoteRequest(
            draft.CounterpartyId.Value, draft.Lines.Select(x => new WorkspaceInputLine(x.ProductId.ToString(), x.Quantity, x.PriceAdjustment)).ToArray()), ct);
        if (quote.IsSuccess)
        {
            return new WorkspaceDraftDetail(draft.Id.Value, draft.Version, draft.Title, draft.Note,
                draft.CounterpartyId.Value, customer, draft.CreatedAtUtc, draft.UpdatedAtUtc,
                quote.Value.Lines.Select(x => new WorkspaceDraftQuotedLine(
                    x.ProductId, x.ProductName, x.Quantity, x.UnitPrice, x.LineAmount, x.PriceAdjustment, x.BaseUnitPrice,
                    x.Currency, x.PriceTypeId, x.PriceTypeName, x.PriceTypeRuleCategoryId)).ToArray(),
                quote.Value.TotalAmount, "Available", null, quote.Value.Totals);
        }

        // A saved draft stays readable when it can no longer be priced; the code says why.
        var lines = await pricing.DescribeDraftLinesAsync(draft.Lines, ct);
        return new WorkspaceDraftDetail(draft.Id.Value, draft.Version, draft.Title, draft.Note,
            draft.CounterpartyId.Value, customer, draft.CreatedAtUtc, draft.UpdatedAtUtc,
            lines, null, "Unavailable", quote.Error!.Code, []);
    }
}
