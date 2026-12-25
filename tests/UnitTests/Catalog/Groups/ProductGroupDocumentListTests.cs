using BuildingBlocks.Domain.Identifiers;
using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Documents;
using UnitTests.BuildingBlocks.Results;

namespace UnitTests.Catalog.Groups;

/// <summary>Spec catalog/016: titles, order, and files of a model's documents.</summary>
public sealed class ProductGroupDocumentListTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("  ", "Инструкция", "TitleUk")]
    [InlineData(null, null, "TitleUk")]
    public void Title_NeedsUkrainian_R03(string? uk, string? ru, string field)
        => Assert.Equal(field, DomainAssert.Fails(ProductGroupDocumentTitle.Create(uk, ru)).Field);

    [Fact]
    public void Title_IsTrimmed_AndLimited_R03()
    {
        var title = DomainAssert.Succeeds(ProductGroupDocumentTitle.Create(" Інструкція ", null));
        Assert.Equal(("Інструкція", ""), (title.Uk, title.Ru));

        var tooLong = new string('а', ProductGroupDocumentTitle.MaxLength + 1);
        Assert.Equal("TitleUk", DomainAssert.Fails(ProductGroupDocumentTitle.Create(tooLong, null)).Field);
        Assert.Equal("TitleRu", DomainAssert.Fails(ProductGroupDocumentTitle.Create("Інструкція", tooLong)).Field);
    }

    [Fact]
    public void Replace_AddsInOrder_AndTheSameEmptyListChangesNothing_R04()
    {
        var list = ProductGroupDocumentList.Create(ProductGroupId.Create(7), Now);
        Assert.False(DomainAssert.Succeeds(list.Replace([], Now.AddHours(1))));
        Assert.Equal(Now, list.UpdatedAt);

        Assert.True(DomainAssert.Succeeds(list.Replace([New(11, "Інструкція"), New(12, "Сертифікат")], Now.AddHours(1))));

        Assert.Equal([(11L, "Інструкція", (short)0), (12L, "Сертифікат", (short)1)],
            list.Documents.Select(item => (item.FileId.Value, item.TitleUk, item.Position)));
        Assert.Equal(Now.AddHours(1), list.UpdatedAt);
    }

    [Fact]
    public void Replace_RefusesTooMany_RepeatedFiles_AndUnknownDocuments_R05()
    {
        var list = ProductGroupDocumentList.Create(ProductGroupId.Create(7), Now);
        var eleven = Enumerable.Range(1, ProductGroupDocumentList.MaxDocuments + 1).Select(id => New(id, "Файл")).ToList();

        Assert.EndsWith("TooMany", DomainAssert.Fails(list.Replace(eleven, Now)).Code);
        Assert.EndsWith("FileRepeated", DomainAssert.Fails(list.Replace([New(1, "А"), New(1, "Б")], Now)).Code);
        Assert.EndsWith("NotFound", DomainAssert.Fails(list.Replace(
            [New(1, "А") with { Id = ProductGroupDocumentId.Create(5) }], Now)).Code);
        Assert.Empty(list.Documents);
    }

    [Fact]
    public void Replace_DoesNotMoveAFileToAnotherDocument_R05()
    {
        var list = ProductGroupDocumentList.Create(ProductGroupId.Create(7), Now);
        DomainAssert.Succeeds(list.Replace([New(1, "А")], Now));

        Assert.EndsWith("FileRepeated", DomainAssert.Fails(list.Replace([New(1, "Б")], Now)).Code);
    }

    private static ProductGroupDocumentEntry New(long fileId, string title)
        => new(null, MediaFileId.Create(fileId), ProductGroupDocumentTitle.Create(title, null).Value);
}
