namespace Reports.Application.Features.Comparison;

/// <summary>What the deviation report compares: pieces sold, or turnover in dollars (owner 2026-12-16: no hryvnias).</summary>
public enum DeviationMeasure
{
    Quantity = 1,
    Turnover = 2,
}

/// <summary>R-15: whose sales are compared: each product over all buyers, or each buyer over all products.</summary>
public enum DeviationSubject
{
    Products = 1,
    Buyers = 2,
}
