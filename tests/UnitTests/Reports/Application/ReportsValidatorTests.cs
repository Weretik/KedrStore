using Reports.Application.Features.Deviations.Queries.GetSalesDeviations;
using Reports.Application.Features.NameLinks.Commands.LinkName;
using Reports.Application.Features.SalesMonths.Commands.UploadSalesMonth;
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
    }

    [Fact]
    public void Upload_NeedsFileUpTo10Megabytes()
    {
        var validator = new UploadSalesMonthValidator();
        Assert.False(validator.Validate(new UploadSalesMonthCommand(null!)).IsValid);
        Assert.False(validator.Validate(new UploadSalesMonthCommand(Upload(0))).IsValid);
        Assert.False(validator.Validate(new UploadSalesMonthCommand(Upload(UploadSalesMonthValidator.MaxUploadBytes + 1)))
            .IsValid);
        Assert.True(validator.Validate(new UploadSalesMonthCommand(Upload(1024))).IsValid);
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
