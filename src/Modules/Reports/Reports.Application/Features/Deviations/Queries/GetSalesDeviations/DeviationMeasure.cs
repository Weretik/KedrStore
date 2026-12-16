namespace Reports.Application.Features.Deviations.Queries.GetSalesDeviations;

/// <summary>What the deviation report compares: pieces sold, or turnover in each currency apart.</summary>
public enum DeviationMeasure
{
    Quantity = 1,
    Turnover = 2,
}
