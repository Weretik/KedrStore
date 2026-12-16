using Reports.Application.Features.Comparison;

namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

/// <summary>
/// R-6, R-15: products or buyers of the stored month <paramref name="Month"/> (any day of it) that sell at least
/// <paramref name="Threshold"/> percent below or above usual or the same month last year, and the new or rare ones apart.
/// </summary>
public sealed record GetSalesDeviationsQuery(
    DateOnly Month,
    int Threshold = GetSalesDeviationsValidator.DefaultThreshold,
    DeviationMeasure Measure = DeviationMeasure.Quantity,
    DeviationSubject Subject = DeviationSubject.Products,
    ComparisonBase Base = ComparisonBase.Usual) : IQuery<Result<SalesDeviationsDto>>;
