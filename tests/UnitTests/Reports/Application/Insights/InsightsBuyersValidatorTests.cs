using Reports.Application.Features.Comparison;
using Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;
using Reports.Application.Features.Insights.Queries.GetSalesAbc;
using Reports.Application.Features.Insights.Queries.GetSalesSeasonality;

namespace UnitTests.Reports.Application.Insights;

/// <summary>Spec reports/002 I-1, I-4, I-5 for R-19, R-20, R-21.</summary>
public sealed class InsightsBuyersValidatorTests
{
    private static readonly DateOnly Jan2025 = new(2025, 1, 1), Dec2026 = new(2026, 12, 31);

    [Fact]
    public void Abc_NeedsAPeriodOfAtMost24Months()
    {
        var validator = new GetSalesAbcValidator();
        Assert.True(validator.Validate(new GetSalesAbcQuery(Jan2025, Dec2026)).IsValid);
        Assert.True(validator.Validate(new GetSalesAbcQuery(Dec2026, Dec2026)).IsValid);
        Assert.False(validator.Validate(new GetSalesAbcQuery(default, Dec2026)).IsValid);
        Assert.False(validator.Validate(new GetSalesAbcQuery(Jan2025, default)).IsValid);
        Assert.False(validator.Validate(new GetSalesAbcQuery(Dec2026, Jan2025)).IsValid);
        Assert.False(validator.Validate(new GetSalesAbcQuery(new DateOnly(2024, 12, 31), Dec2026)).IsValid);
    }

    [Fact]
    public void Abc_NeedsKnownSubjectAndClass_AndAPageSizeOf25_50Or100()
    {
        var validator = new GetSalesAbcValidator();
        Assert.False(validator.Validate(new GetSalesAbcQuery(Jan2025, Dec2026, 0)).IsValid);
        Assert.False(validator.Validate(new GetSalesAbcQuery(Jan2025, Dec2026, DeviationSubject.Buyers, 0)).IsValid);
        Assert.True(validator.Validate(new GetSalesAbcQuery(Jan2025, Dec2026, DeviationSubject.Buyers, AbcClass.C,
            "замок", 2, 100)).IsValid);
        Assert.False(validator.Validate(new GetSalesAbcQuery(Jan2025, Dec2026, Page: 0)).IsValid);
        Assert.False(validator.Validate(new GetSalesAbcQuery(Jan2025, Dec2026, PageSize: 30)).IsValid);
        Assert.False(validator.Validate(new GetSalesAbcQuery(Jan2025, Dec2026, Search: new string('x', 201))).IsValid);
    }

    [Fact]
    public void Seasonality_NeedsAPageSizeOf25_50Or100()
    {
        var validator = new GetSalesSeasonalityValidator();
        Assert.True(validator.Validate(new GetSalesSeasonalityQuery()).IsValid);
        Assert.True(validator.Validate(new GetSalesSeasonalityQuery(false, "ручка", 3, 25)).IsValid);
        Assert.False(validator.Validate(new GetSalesSeasonalityQuery(PageSize: 10)).IsValid);
        Assert.False(validator.Validate(new GetSalesSeasonalityQuery(Page: 0)).IsValid);
        Assert.False(validator.Validate(new GetSalesSeasonalityQuery(Search: new string('x', 201))).IsValid);
    }

    [Fact]
    public void Suggestions_NeedABuyer()
    {
        var validator = new GetBuyerSuggestionsValidator();
        Assert.True(validator.Validate(new GetBuyerSuggestionsQuery("оріон тов")).IsValid);
        Assert.False(validator.Validate(new GetBuyerSuggestionsQuery("")).IsValid);
        Assert.False(validator.Validate(new GetBuyerSuggestionsQuery(new string('x', 301))).IsValid);
    }
}
