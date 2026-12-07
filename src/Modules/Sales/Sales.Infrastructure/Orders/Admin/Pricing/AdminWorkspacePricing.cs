using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BuildingBlocks.Domain.Monetary;
using Catalog.Contracts.Sales;
using Sales.Application.Abstractions.Orders;
using Sales.Application.Features.OrderWorkspace.Shared;
using Sales.Domain.Orders.Errors;
using Sales.Domain.Orders.Pricing;
using Sales.Application.Abstractions.Workspace.Pricing;
using Sales.Application.Abstractions.Workspace.Drafts;

namespace Sales.Infrastructure.Orders;

internal sealed class AdminWorkspacePricing(ICatalogSalesReader catalog, CustomerPriceResolver prices) : IWorkspacePricing
{
    internal async Task<IReadOnlyList<WorkspaceDraftQuotedLine>> DescribeDraftLinesAsync(
        IReadOnlyCollection<OrderDraftLine> lines, CancellationToken ct)
    {
        var ids = lines.Select(x => x.ProductId.Value).Distinct().ToArray();
        var products = (await catalog.GetProductsAsync(ids, ct)).ToDictionary(x => x.Id, x => x.Name);
        return lines.Select(x =>
        {
            products.TryGetValue(x.ProductId.Value, out var name);
            return new WorkspaceDraftQuotedLine(x.ProductId.ToString(), name, x.Quantity, null, null, x.PriceAdjustment, null, null, null, null, null);
        }).ToArray();
    }

    public Task<DomainResult<WorkspaceCustomerPrices>> GetCustomerPricesAsync(
        WorkspaceCustomerPricesRequest request, CancellationToken ct)
        => prices.GetCustomerPricesAsync(request, ct);

    /// <summary>
    /// Prices the lines for the customer. The request passed the workspace validators; a stored draft is checked here
    /// again because its lines were saved under the rules of that time.
    /// </summary>
    public async Task<DomainResult<WorkspaceQuote>> QuoteAsync(WorkspaceQuoteRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var lines = WorkspaceInputRules.CheckLines(request.CounterpartyId, request.Lines);
        if (lines.IsFailure)
            return lines.Error!;

        var counterpartyId = request.CounterpartyId.Trim();
        var ids = request.Lines.Select(x => int.Parse(x.ProductId, CultureInfo.InvariantCulture)).ToArray();
        var resolved = await prices.ResolveAsync(counterpartyId, ids, ct);
        if (resolved.IsFailure)
            return resolved.Error!;
        var products = resolved.Value;
        if (products.Count != ids.Length)
            return WorkspaceErrors.ProductNotFound();

        var quoteLines = new List<WorkspaceQuoteLine>(request.Lines.Count);
        var amounts = new List<Money>(request.Lines.Count);
        var adjustments = new List<Money>(request.Lines.Count);
        foreach (var line in request.Lines)
        {
            var product = products[int.Parse(line.ProductId, CultureInfo.InvariantCulture)];
            var priced = OrderLinePricing.Price(product.Name, product.Stock, product.UnitPrice, line.Quantity,
                line.PriceAdjustment);
            if (priced.IsFailure)
                return priced.Error!;
            var value = priced.Value;
            quoteLines.Add(new WorkspaceQuoteLine(line.ProductId, product.Name, line.Quantity, value.UnitPrice.Amount,
                value.LineAmount.Amount, value.BaseUnitPrice.Amount, line.PriceAdjustment, value.LineAmount.Currency.Value,
                product.PriceTypeId, product.PriceTypeName, product.RuleCategoryId));
            amounts.Add(value.LineAmount);
            var adjustment = Money.Create(line.PriceAdjustment, value.LineAmount.Currency).Value.Multiply(line.Quantity);
            if (adjustment.IsFailure)
                return OrderPricingErrors.AmountOverflow();
            adjustments.Add(adjustment.Value);
        }

        var totals = OrderLinePricing.Totals(amounts);
        if (totals.IsFailure)
            return totals.Error!;
        var adjustmentTotals = OrderLinePricing.Totals(adjustments);
        if (adjustmentTotals.IsFailure)
            return adjustmentTotals.Error!;
        var currencyTotals = totals.Value.Amounts
            .Select(total => new WorkspaceCurrencyTotal(total.Currency.Value, total.Amount,
                adjustmentTotals.Value.For(total.Currency).Amount))
            .ToArray();
        // Spec sales/010 R-04: a line that changes currency changes the quote, so the checkout sees a new fingerprint.
        var canonical = string.Join("|", quoteLines.OrderBy(x => x.ProductId, StringComparer.Ordinal)
            .Select(x => string.Create(CultureInfo.InvariantCulture,
                $"{x.ProductId}:{x.Quantity}:{x.BaseUnitPrice:0.00##}:{x.PriceAdjustment:0.00}:{x.Currency}")));
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{counterpartyId}|{canonical}")));
        // The mobile app reads the legacy total as hryvnias, so it holds only the hryvnia lines (spec sales/010 R-12).
        return new WorkspaceQuote(counterpartyId, quoteLines, totals.Value.For(CurrencyCode.Uah).Amount, fingerprint,
            currencyTotals);
    }
}
