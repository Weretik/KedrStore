using Reports.Domain.CodeLinks;
using Reports.Domain.Names;
using Reports.Domain.StockMonths;

namespace UnitTests.Reports.Domain;

/// <summary>Spec reports/003 S-9 and S-10: a manual code link, «Не товар», «Не потрібен».</summary>
public sealed class CodeLinkTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 18, 0, 0, TimeSpan.Zero);
    private static readonly ReportName Name = ReportName.Create("CLASS  Ущільнювач PU E 9*4mm (чорний)").Value;

    [Fact]
    public void Link_KeepsTheNameKeyAndTheCode()
    {
        var link = CodeLink.LinkTo(Name, StockCode.Create("27116").Value, Now);

        Assert.Equal("class ущільнювач pu e 9*4mm (чорний)", link.NameKey);
        Assert.Equal("27116", link.Code);
        Assert.False(link.NotProduct);
    }

    [Fact]
    public void NotProduct_DropsTheCode_AndACodeDropsTheMark()
    {
        var link = CodeLink.LinkTo(Name, StockCode.Create("1").Value, Now);

        link.SetNotProduct(Now.AddMinutes(1));
        Assert.Null(link.Code);
        Assert.True(link.NotProduct);

        link.Relink(StockCode.Create("2").Value, Now.AddMinutes(2));
        Assert.Equal("2", link.Code);
        Assert.False(link.NotProduct);
        Assert.Equal(Now.AddMinutes(2), link.UpdatedAt);
    }

    [Fact]
    public void SameCodeAgain_ChangesNothing()
    {
        var link = CodeLink.LinkTo(Name, StockCode.Create("1").Value, Now);
        link.Relink(StockCode.Create("1").Value, Now.AddMinutes(5));
        Assert.Null(link.UpdatedAt);
    }

    [Fact]
    public void HiddenCode_KeepsTheCode() =>
        Assert.Equal("27339", HiddenStockCode.Create(StockCode.Create("27339").Value, Now).Code);
}
