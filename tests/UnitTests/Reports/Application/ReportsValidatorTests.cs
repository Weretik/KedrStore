using Reports.Application.Features.Comparison;
using Reports.Application.Features.Overview.Queries.GetSalesOverview;
using Reports.Application.Features.Deviations.Queries.GetSalesDeviations;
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
        Assert.False(validator.Validate(new QueueSalesUploadCommand(null!, SalesUploadSource.Admin)).IsValid);
        Assert.False(validator.Validate(new QueueSalesUploadCommand(Upload(0), SalesUploadSource.Admin)).IsValid);
        Assert.False(validator.Validate(new QueueSalesUploadCommand(Upload(QueueSalesUploadValidator.MaxUploadBytes + 1),
            SalesUploadSource.Admin)).IsValid);
        Assert.False(validator.Validate(new QueueSalesUploadCommand(Upload(1024), (SalesUploadSource)9)).IsValid);
        Assert.True(validator.Validate(new QueueSalesUploadCommand(Upload(1024), SalesUploadSource.Key)).IsValid);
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

    private static SalesReportUpload Upload(long length) => new("report.xlsx", length, () => Stream.Null);
}
