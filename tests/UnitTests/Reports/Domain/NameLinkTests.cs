using Reports.Domain.NameLinks;
using Reports.Domain.Names;

namespace UnitTests.Reports.Domain;

/// <summary>Spec reports/001 R-7, R-8.</summary>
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
}
