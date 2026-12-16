using BuildingBlocks.Application.Text;

namespace Reports.Application.Features.SalesMonths.Queries.GetSalesBuyers;

public sealed class GetSalesBuyersHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesBuyersQuery, Result<IReadOnlyList<SalesBuyerDto>>>
{
    public async ValueTask<Result<IReadOnlyList<SalesBuyerDto>>> Handle(GetSalesBuyersQuery query,
        CancellationToken cancellationToken)
    {
        var lines = db.SalesLines.AsNoTracking();
        // The key is lower case: LIKE with a lower-case pattern ignores case; a trigram index serves it.
        foreach (var pattern in SearchWords.Patterns(ReportName.KeyOf(query.Search)))
            lines = lines.Where(line => EF.Functions.Like(line.BuyerKey, pattern, SearchWords.EscapeCharacter));

        var buyers = await lines
            .GroupBy(line => line.BuyerKey)
            .OrderBy(group => group.Key)
            .Select(group => new { Key = group.Key, Name = group.Max(line => line.BuyerName)! })
            .Take(query.Limit)
            .ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<SalesBuyerDto>>(
            buyers.Select(buyer => new SalesBuyerDto(buyer.Key, buyer.Name)).ToList());
    }
}
