using Reports.Application.Features.CodeLinks.Commands.SetCodeHidden;
using Reports.Application.Features.CodeLinks.Commands.SetCodeLink;
using Reports.Application.Features.StockAnalysis.Queries.GetSlowStock;
using Reports.Application.Features.StockAnalysis.Queries.GetStockAbc;
using Reports.Application.Features.StockAnalysis.Queries.GetStockForecast;
using Reports.Application.Features.StockAnalysis.Queries.GetStockProduct;
using Reports.Application.Features.StockUploads.Commands.QueueStockUpload;
using Reports.Application.Features.Uploads.Files;

namespace UnitTests.Reports.Application.Stock;

/// <summary>Spec reports/003 S-2, S-9, S-10 and S-23: what the stock requests accept.</summary>
public sealed class StockValidatorTests
{
    [Fact]
    public void Upload_NeedsAFileUpTo20Megabytes()
    {
        var validator = new QueueStockUploadValidator();

        Assert.False(validator.Validate(new QueueStockUploadCommand(null!)).IsValid);
        Assert.False(validator.Validate(new QueueStockUploadCommand(Upload(0))).IsValid);
        Assert.False(validator.Validate(new QueueStockUploadCommand(Upload(ReportFileRules.MaxUploadBytes + 1))).IsValid);
        Assert.True(validator.Validate(new QueueStockUploadCommand(Upload(1024))).IsValid);
    }

    [Fact]
    public void Lists_CheckMonthPageGroupAndTheirOwnChoices()
    {
        var slow = new GetSlowStockValidator();

        Assert.True(slow.Validate(new GetSlowStockQuery(new DateOnly(2026, 11, 1))).IsValid);
        Assert.False(slow.Validate(new GetSlowStockQuery(DateOnly.MinValue)).IsValid);
        Assert.False(slow.Validate(new GetSlowStockQuery(MinMonths: 4)).IsValid);
        Assert.False(slow.Validate(new GetSlowStockQuery(Mode: 0)).IsValid);
        Assert.False(slow.Validate(new GetSlowStockQuery(PageSize: 30)).IsValid);
        Assert.False(slow.Validate(new GetSlowStockQuery(Group: new string('г', 301))).IsValid);
        Assert.False(new GetStockForecastValidator().Validate(new GetStockForecastQuery(Cover: 4)).IsValid);
        Assert.False(new GetStockAbcValidator().Validate(new GetStockAbcQuery(Class: 0)).IsValid);
    }

    [Theory]
    [InlineData("7319", true)]
    [InlineData("73A9", false)]
    [InlineData("", false)]
    public void Product_AndHiddenCode_NeedADigitCode(string code, bool valid)
    {
        Assert.Equal(valid, new GetStockProductValidator().Validate(new GetStockProductQuery(code)).IsValid);
        Assert.Equal(valid, new SetCodeHiddenValidator().Validate(new SetCodeHiddenCommand(code, true)).IsValid);
    }

    [Fact]
    public void CodeLink_TakesACodeOrNotProduct_NotBoth()
    {
        var validator = new SetCodeLinkValidator();

        Assert.True(validator.Validate(new SetCodeLinkCommand("Ручка", "7319", false)).IsValid);
        Assert.True(validator.Validate(new SetCodeLinkCommand("Ручка", null, true)).IsValid);
        Assert.True(validator.Validate(new SetCodeLinkCommand("Ручка", null, false)).IsValid);
        Assert.False(validator.Validate(new SetCodeLinkCommand("Ручка", "7319", true)).IsValid);
        Assert.False(validator.Validate(new SetCodeLinkCommand("Ручка", "73A9", false)).IsValid);
        Assert.False(validator.Validate(new SetCodeLinkCommand("", "7319", false)).IsValid);
    }

    private static ReportFileUpload Upload(long length) => new("move.xlsx", length, () => Stream.Null);
}
