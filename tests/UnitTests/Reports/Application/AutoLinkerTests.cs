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

    [Fact]
    public void Match_FallsBackToTheNameWithoutItsUnit_WhenNoExactKeyMatches()
    {
        DirectoryEntry[] products =
        [
            new("301", "Ручка Апекс AL"),
            new("302", "Петля 100 (пара)"),
        ];
        ReportName[] names =
        [
            ReportName.Create("Ручка  Апекс AL (шт.)").Value,
            ReportName.Create("Петля 100 (пара)").Value,
        ];

        var links = AutoLinker.Match(NameLinkKind.Product, names, products, DateTimeOffset.UnixEpoch);

        Assert.Equal(["301", "302"], links.Select(link => link.TargetCode).Order());
    }

    [Theory]
    [InlineData("ручка апекс (шт.)", "ручка апекс")]
    [InlineData("петля (пара)", "петля")]
    [InlineData("ручка апекс (шт.) (шт.)", "ручка апекс")]
    [InlineData("замок (для дверей металевих та дерев'яних)", "замок (для дверей металевих та дерев'яних)")]
    [InlineData("оріон тов", "оріон тов")]
    public void WithoutUnit_DropsOnlyAShortBracketAtTheEnd(string key, string expected) =>
        Assert.Equal(expected, ReportName.WithoutUnit(key));
}
