using Reports.Application.Abstractions.Directory;
using Reports.Application.Features.NameLinks.Shared;
using Reports.Domain.NameLinks;
using Reports.Domain.Names;

namespace UnitTests.Reports.Application;

/// <summary>Spec reports/001 R-7: a name links itself only to the one record with the same key.</summary>
public sealed class AutoLinkerTests
{
    [Fact]
    public void Match_LinksExactKey_AndSkipsAmbiguousOrMissing()
    {
        DirectoryEntry[] products =
        [
            new("101", "CLASS Замок висячий KOS 50 (шт.)"),
            new("201", "KEDR циліндр"),
            new("202", "kedr   ЦИЛІНДР"),
        ];
        ReportName[] names =
        [
            ReportName.Create("CLASS  Замок висячий KOS 50 (шт.)").Value,
            ReportName.Create("KEDR циліндр").Value,
            ReportName.Create("Невідомий товар").Value,
        ];

        var links = AutoLinker.Match(NameLinkKind.Product, names, products, DateTimeOffset.UnixEpoch);

        var link = Assert.Single(links);
        Assert.Equal("101", link.TargetCode);
        Assert.False(link.IsManual);
        Assert.Equal("CLASS  Замок висячий KOS 50 (шт.)", link.Name);
    }
}
