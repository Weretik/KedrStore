using Reports.Application.Features.Comparison;
using Reports.Domain.SalesMonths;

namespace UnitTests.Reports.Application;

/// <summary>Spec reports/001 R-6, R-23.</summary>
public sealed class DeviationRulesTests
{
    [Fact]
    public void FarBelowUsual_Sags_FarAbove_IsOverNorm_CloseIsNormal()
    {
        decimal[] previous = [100, 100, 100, 100];

        Assert.Equal(TrendKind.Sagging, DeviationRules.Evaluate(previous, 70, 1m, 30).Kind);
        Assert.Equal(TrendKind.Normal, DeviationRules.Evaluate(previous, 71, 1m, 30).Kind);
        Assert.Equal(TrendKind.OverNorm, DeviationRules.Evaluate(previous, 130, 1m, 30).Kind);
        Assert.Equal(TrendKind.Normal, DeviationRules.Evaluate(previous, 129, 1m, 30).Kind);

        var nothing = DeviationRules.Evaluate(previous, 0, 1m, 30);
        Assert.Equal(TrendKind.Sagging, nothing.Kind);
        Assert.Equal(-100m, nothing.DifferencePercent);
    }

    [Fact]
    public void Usual_IsAverageWithZeros_ScaledToThePeriod()
    {
        var trend = DeviationRules.Evaluate([100, 0, 200, 100], 100, 16m / 31m, 30);

        Assert.Equal(Math.Round(100m * 16m / 31m, 2), trend.Usual);
        Assert.Equal(3, trend.MonthsSold);
        Assert.Equal(TrendKind.OverNorm, trend.Kind);
    }

    [Fact]
    public void Usual_IsTheMedian_SoOneSpikeDoesNotLiftIt_TheMeanStandsNextToIt()
    {
        var trend = DeviationRules.Evaluate([100, 90, 110, 500, 100], 80, 1m, 30);

        Assert.Equal(100m, trend.Usual);
        Assert.Equal(180m, trend.Mean);
        Assert.Equal(TrendKind.Normal, trend.Kind);
    }

    [Theory]
    [InlineData(new[] { 3.0, 1.0, 2.0 }, 2.0)]
    [InlineData(new[] { 4.0, 1.0, 2.0, 3.0 }, 2.5)]
    [InlineData(new double[0], 0.0)]
    public void Median_IsTheMiddleValue(double[] values, double expected) =>
        Assert.Equal((decimal)expected, MonthStatistics.Median(values.Select(value => (decimal)value)));

    [Theory]
    [InlineData(new double[0], TrendKind.Rare)]
    [InlineData(new double[] { 10 }, TrendKind.Rare)]
    [InlineData(new double[] { 10, 0, 0, 0, 0 }, TrendKind.Rare)]
    [InlineData(new double[] { 10, 10, 0, 0, 0 }, TrendKind.Rare)]
    [InlineData(new double[] { 10, 10, 0, 0 }, TrendKind.Normal)]
    public void SoldInFewerThanHalfOrTwoMonths_IsRare(double[] previous, TrendKind expected) =>
        Assert.Equal(expected,
            DeviationRules.Evaluate(previous.Select(value => (decimal)value).ToList(), 5, 1m, 30).Kind);

    [Fact]
    public void PartOfMonth_CountsAsWholeMonth()
    {
        var part = ReportPeriod.Create(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 16)).Value;

        Assert.Equal(62m, DeviationRules.ToWholeMonth(32m, part));
        Assert.Equal(16m / 31m, DeviationRules.Share(part));
    }

    [Fact]
    public void LastYear_IsTheBase_ScaledToThePeriod_AndNothingThenIsNew()
    {
        Assert.Equal(TrendKind.Sagging, DeviationRules.EvaluateAgainstLastYear(100, 70, 1m, 30).Kind);
        Assert.Equal(TrendKind.OverNorm, DeviationRules.EvaluateAgainstLastYear(100, 130, 1m, 30).Kind);
        var half = DeviationRules.EvaluateAgainstLastYear(100, 50, 0.5m, 30);
        Assert.Equal(TrendKind.Normal, half.Kind);
        Assert.Equal(50m, half.Usual);
        Assert.Equal(TrendKind.Rare, DeviationRules.EvaluateAgainstLastYear(0, 5, 1m, 30).Kind);
    }
}
