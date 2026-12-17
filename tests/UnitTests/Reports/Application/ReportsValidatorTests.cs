using Reports.Application.Features.Uploads.Files;
using Reports.Application.Features.Comparison;
using Reports.Application.Features.Overview.Queries.GetSalesOverview;
using Reports.Application.Features.Deviations.Queries.GetSalesDeviations;
using Reports.Application.Features.Insights.Queries.GetBuyerFlow;
using Reports.Application.Features.Insights.Queries.GetBuyerSuggestions;
using Reports.Application.Features.Insights.Queries.GetSalesAbc;
using Reports.Application.Features.Insights.Queries.GetSalesSeasonality;
using Reports.Application.Features.Insights.Queries.GetYearOverYear;
using Reports.Application.Features.NameLinks.Commands.LinkName;
using Reports.Application.Features.SalesUploads.Commands.QueueSalesUpload;
using Reports.Application.Features.SalesUploads.Queries.GetSalesUpload;
using Reports.Domain.SalesUploads;
using Reports.Domain.NameLinks;

namespace UnitTests.Reports.Application;

public sealed class ReportsValidatorTests
{
    [Theory]
    [InlineData(5, true)]
    [InlineData(300, true)]
    [InlineData(4, false)]
    [InlineData(301, false)]
    public void Threshold_IsFiveToThreeHundredPercent(int threshold, bool valid) =>
        Assert.Equal(valid, new GetSalesDeviationsValidator()
            .Validate(new GetSalesDeviationsQuery(new DateOnly(2026, 11, 1), threshold)).IsValid);

    [Fact]
    public void Deviations_NeedMonthAndKnownMeasure()
    {
        var validator = new GetSalesDeviationsValidator();
        Assert.False(validator.Validate(new GetSalesDeviationsQuery(default)).IsValid);
        Assert.False(validator.Validate(new GetSalesDeviationsQuery(new DateOnly(2026, 11, 1), 30, 0)).IsValid);
        Assert.False(validator.Validate(new GetSalesDeviationsQuery(new DateOnly(2026, 11, 1), 30,
            DeviationMeasure.Turnover, 0)).IsValid);
        Assert.False(validator.Validate(new GetSalesDeviationsQuery(new DateOnly(2026, 11, 1), 30,
            DeviationMeasure.Turnover, DeviationSubject.Buyers, 0)).IsValid);
        Assert.True(validator.Validate(new GetSalesDeviationsQuery(new DateOnly(2026, 11, 1), 30,
            DeviationMeasure.Turnover, DeviationSubject.Buyers, ComparisonBase.LastYear)).IsValid);
        var overview = new GetSalesOverviewValidator();
        Assert.False(overview.Validate(new GetSalesOverviewQuery(default)).IsValid);
        Assert.False(overview.Validate(new GetSalesOverviewQuery(new DateOnly(2026, 11, 1), 0)).IsValid);
        Assert.True(overview.Validate(new GetSalesOverviewQuery(new DateOnly(2026, 11, 1))).IsValid);
    }

    [Fact]
    public void Upload_NeedsFileUpTo20Megabytes()
    {
        var validator = new QueueSalesUploadValidator();
        Assert.False(validator.Validate(new QueueSalesUploadCommand(null!)).IsValid);
        Assert.False(validator.Validate(new QueueSalesUploadCommand(Upload(0))).IsValid);
        Assert.False(validator.Validate(new QueueSalesUploadCommand(Upload(ReportFileRules.MaxUploadBytes + 1))).IsValid);
        Assert.True(validator.Validate(new QueueSalesUploadCommand(Upload(1024))).IsValid);
    }

    [Fact]
    public void UploadStatus_NeedsId()
    {
        var validator = new GetSalesUploadValidator();
        Assert.False(validator.Validate(new GetSalesUploadQuery(Guid.Empty)).IsValid);
        Assert.True(validator.Validate(new GetSalesUploadQuery(Guid.NewGuid())).IsValid);
    }

    [Fact]
    public void Link_NeedsKindNameAndCode()
    {
        var validator = new LinkNameValidator();
        Assert.True(validator.Validate(new LinkNameCommand(NameLinkKind.Buyer, "ОРІОН ТОВ", "000001")).IsValid);
        Assert.False(validator.Validate(new LinkNameCommand(0, "ОРІОН ТОВ", "000001")).IsValid);
        Assert.False(validator.Validate(new LinkNameCommand(NameLinkKind.Buyer, " ", "000001")).IsValid);
        Assert.False(validator.Validate(new LinkNameCommand(NameLinkKind.Buyer, "ОРІОН ТОВ", "")).IsValid);
    }

    // Spec reports/002 I-1, I-4, R-17, R-18.
    [Theory]
    [InlineData("2026-01-01", "2026-01-31", true)]
    [InlineData("2025-01-15", "2026-12-31", true)]
    [InlineData("2024-12-31", "2026-12-01", false)]
    [InlineData("2026-03-01", "2026-02-28", false)]
    [InlineData("0001-01-01", "2026-02-28", false)]
    [InlineData("2026-03-01", "0001-01-01", false)]
    public void YearOverYear_TakesAPeriodOfUpTo24Months(string from, string to, bool valid) =>
        Assert.Equal(valid, new GetYearOverYearValidator()
            .Validate(new GetYearOverYearQuery(DateOnly.Parse(from), DateOnly.Parse(to))).IsValid);

    [Fact]
    public void YearOverYear_NeedsKnownSubjectGroupAndPage()
    {
        var validator = new GetYearOverYearValidator();
        DateOnly month = new(2026, 11, 1);
        Assert.False(validator.Validate(new GetYearOverYearQuery(month, month, 0)).IsValid);
        Assert.False(validator.Validate(new GetYearOverYearQuery(month, month, DeviationSubject.Buyers, 0)).IsValid);
        Assert.False(validator.Validate(new GetYearOverYearQuery(month, month, Page: 0)).IsValid);
        Assert.False(validator.Validate(new GetYearOverYearQuery(month, month, PageSize: 30)).IsValid);
        Assert.False(validator.Validate(new GetYearOverYearQuery(month, month, Search: new string('a', 201))).IsValid);
        Assert.True(validator.Validate(new GetYearOverYearQuery(month, month, DeviationSubject.Buyers,
            YearOverYearGroup.Decline, "замок", 2, 100)).IsValid);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(12, true)]
    [InlineData(1, false)]
    [InlineData(13, false)]
    public void BuyerFlow_LostAfterIsTwoToTwelveMonths(int lostAfter, bool valid)
    {
        DateOnly month = new(2026, 11, 1);
        Assert.Equal(valid, new GetBuyerFlowValidator().Validate(new GetBuyerFlowQuery(month, month, lostAfter)).IsValid);
    }

    [Fact]
    public void BuyerFlow_NeedsAPeriodKnownGroupAndPage()
    {
        var validator = new GetBuyerFlowValidator();
        DateOnly month = new(2026, 11, 1);
        Assert.False(validator.Validate(new GetBuyerFlowQuery(month, month.AddMonths(-1))).IsValid);
        Assert.False(validator.Validate(new GetBuyerFlowQuery(month, month, Group: 0)).IsValid);
        Assert.False(validator.Validate(new GetBuyerFlowQuery(month, month, PageSize: 0)).IsValid);
        Assert.True(validator.Validate(new GetBuyerFlowQuery(month, month, 3, BuyerFlowGroup.Lost, "орі", 1, 25)).IsValid);
    }

    // Spec reports/002 I-1, I-4, R-19, R-20, R-21.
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

    private static ReportFileUpload Upload(long length) => new("report.xlsx", length, () => Stream.Null);
}
