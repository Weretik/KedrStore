using Reports.Domain.NameLinks;
using Reports.Domain.Names;

namespace UnitTests.Reports.Domain;

/// <summary>Spec reports/001 R-7, R-8, R-10.</summary>
public sealed class NameLinkTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ManualChoice_ReplacesAutomaticLink()
    {
        var name = ReportName.Create("ОРІОН ТОВ").Value;
        var link = NameLink.CreateAutomatic(NameLinkKind.Buyer, name, LinkTarget.Create("000001", "Оріон ТОВ").Value,
            Now).Value;
        Assert.False(link.IsManual);
        Assert.Equal("оріон тов", link.NameKey);

        link.LinkByHand(LinkTarget.Create(" 000777 ", "ОРІОН ТОВ (Київ)").Value, Now.AddDays(1));

        Assert.True(link.IsManual);
        Assert.Equal("000777", link.TargetCode);
        Assert.Equal("ОРІОН ТОВ (Київ)", link.TargetName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Target_NeedsCode(string code) => Assert.True(LinkTarget.Create(code, "Назва").IsFailure);

    [Fact]
    public void UnknownKind_IsRefused() =>
        Assert.True(NameLink.CreateManual((NameLinkKind)7, ReportName.Create("x").Value,
            LinkTarget.Create("1", "x").Value, Now).IsFailure);

    [Fact]
    public void NotInAdminMark_HasNoTarget_AndOnlyBuyersCanHaveIt()
    {
        var name = ReportName.Create("ЧП Сидоренко").Value;

        var mark = NameLink.CreateNotInAdmin(NameLinkKind.Buyer, name, Now).Value;

        Assert.True(mark.NotInAdmin);
        Assert.True(mark.IsManual);
        Assert.Null(mark.TargetCode);
        Assert.Null(mark.Target);
        Assert.True(NameLink.CreateNotInAdmin(NameLinkKind.Product, name, Now).IsFailure);
    }

    [Fact]
    public void MarkingALinkedBuyer_DropsTheLink_AndAHandLinkClearsTheMark()
    {
        var link = NameLink.CreateAutomatic(NameLinkKind.Buyer, ReportName.Create("ОРІОН ТОВ").Value,
            LinkTarget.Create("000001", "Оріон ТОВ").Value, Now).Value;

        Assert.True(link.MarkNotInAdmin(Now).IsSuccess);
        Assert.True(link.NotInAdmin);
        Assert.Null(link.TargetCode);

        link.LinkByHand(LinkTarget.Create("000002", "Оріон").Value, Now);
        Assert.False(link.NotInAdmin);
        Assert.Equal("000002", link.TargetCode);
    }

    [Fact]
    public void FoundClient_ReplacesOnlyAMark()
    {
        var mark = NameLink.CreateNotInAdmin(NameLinkKind.Buyer, ReportName.Create("ЧП Сидоренко").Value, Now).Value;
        mark.LinkFoundClient(LinkTarget.Create("000900", "ЧП Сидоренко").Value, Now.AddDays(3));
        Assert.False(mark.NotInAdmin);
        Assert.False(mark.IsManual);
        Assert.Equal("000900", mark.TargetCode);

        var manual = NameLink.CreateManual(NameLinkKind.Buyer, ReportName.Create("ОРІОН ТОВ").Value,
            LinkTarget.Create("000777", "Оріон").Value, Now).Value;
        manual.LinkFoundClient(LinkTarget.Create("000001", "ОРІОН ТОВ").Value, Now);
        Assert.Equal("000777", manual.TargetCode);
        Assert.True(manual.IsManual);
    }

    [Fact]
    public void ProductCannotBeMarked() =>
        Assert.True(NameLink.CreateAutomatic(NameLinkKind.Product, ReportName.Create("Ручка").Value,
            LinkTarget.Create("1", "Ручка").Value, Now).Value.MarkNotInAdmin(Now).IsFailure);
}
