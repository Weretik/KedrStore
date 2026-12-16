namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

/// <summary>
/// R-6: products of the stored month <paramref name="Month"/> (any day of it) that sell at least
/// <paramref name="Threshold"/> percent below or above usual, and the new or rare ones apart.
/// </summary>
public sealed record GetSalesDeviationsQuery(
    DateOnly Month,
    int Threshold = GetSalesDeviationsValidator.DefaultThreshold,
    DeviationMeasure Measure = DeviationMeasure.Quantity) : IQuery<Result<SalesDeviationsDto>>;
