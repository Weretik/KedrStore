using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviationItem;

/// <summary>
/// R-16: one product or buyer of the deviation report (owner 2026-12-16, «Графік»): its amount in every stored month
/// and, for the chosen month, which buyers (of a product) or products (of a buyer) made the difference.
/// </summary>
public sealed record GetSalesDeviationItemQuery(
    DateOnly Month,
    string Key,
    DeviationSubject Subject = DeviationSubject.Products,
    DeviationMeasure Measure = DeviationMeasure.Quantity,
    ComparisonBase Base = ComparisonBase.Usual) : IQuery<Result<SalesDeviationItemDto>>;
