using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

/// <summary>
/// Spec reports/002 R-20: the stored months (one short read), the dollars per product and whole stored month (one
/// grouped read), the codes of those products (one read), then <see cref="SeasonalityCalculator"/>.
/// </summary>
public sealed class GetSalesSeasonalityHandler(IReadReportsDbContext db)
    : IQueryHandler<GetSalesSeasonalityQuery, Result<SeasonalityDto>>
{
    public async ValueTask<Result<SeasonalityDto>> Handle(GetSalesSeasonalityQuery query,
        CancellationToken cancellationToken)
    {
        var stored = await SalesPeriod.LoadStoredAsync(db, cancellationToken);
        var whole = stored.Where(period => period.IsWholeMonth).Select(period => period.Month).ToList();
        if (whole.Count < SeasonalityCalculator.MinWholeMonths)
            return Result.Success(SeasonalityCalculator.Build(stored, query, [], new Dictionary<string, string>()));

        var sums = await KeyMonthSum.LoadAsync(db, DeviationSubject.Products, whole, cancellationToken);
        var codes = await InsightNames.CodesAsync(db, NameLinkKind.Product,
            sums.Select(sum => sum.Key).Distinct().ToList(), cancellationToken);
        return Result.Success(SeasonalityCalculator.Build(stored, query, sums, codes));
    }
}
