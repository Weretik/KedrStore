using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Shared;

namespace Reports.Application.Features.Insights.Queries.GetSalesAbc;

/// <summary>
/// Spec reports/002 R-19: the stored months (one short read), the dollars per key and month of the period and its base
/// (one grouped read), the codes of those names (one read), then <see cref="AbcCalculator"/>. Hryvnia lines are left out.
/// </summary>
public sealed class GetSalesAbcHandler(IReadReportsDbContext db) : IQueryHandler<GetSalesAbcQuery, Result<AbcDto>>
{
    public async ValueTask<Result<AbcDto>> Handle(GetSalesAbcQuery query, CancellationToken cancellationToken)
    {
        var period = await SalesPeriod.LoadAsync(db, query.From, query.To, cancellationToken);
        if (period is null)
            return Result<AbcDto>.NotFound("За цей період ще нічого не завантажено.");

        var sums = await KeyMonthSum.LoadAsync(db, query.Subject, [.. period.Months, .. period.BaseMonths],
            cancellationToken);
        var codes = await InsightNames.CodesAsync(db,
            query.Subject == DeviationSubject.Buyers ? NameLinkKind.Buyer : NameLinkKind.Product,
            sums.Select(sum => sum.Key).Distinct().ToList(), cancellationToken);
        return Result.Success(AbcCalculator.Build(period, query, sums, codes));
    }
}
