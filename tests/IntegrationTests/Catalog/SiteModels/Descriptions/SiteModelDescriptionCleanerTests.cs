using global::Catalog.Infrastructure.Integrations.Html;
using IntegrationTests.Catalog.ProductMedia;

namespace IntegrationTests.Catalog.SiteModels.Descriptions;

public sealed class SiteModelDescriptionCleanerTests
{
    private const string Picture =
        "<img alt=\"Завіса\" width=\"800\" height=\"600\" data-media-file-id=\"20\" src=\"https://images-kedr.cdn.express/library/a.webp\">";

    private readonly FakeProductMediaLibrary _library = new();
    private readonly SiteModelDescriptionCleaner _cleaner;

    public SiteModelDescriptionCleanerTests()
    {
        _library.Add(20, "library/a.webp");
        _cleaner = new SiteModelDescriptionCleaner(_library);
    }

    [Fact]
    public async Task Clean_KeepsTheFormattingOfTheEditor_AndGivesItsPlainText()
    {
        const string html = "<h2>Переваги</h2><p>Тиха <strong>робота</strong><br>без мастила</p>" +
            "<ul><li><p>Сталь</p></li><li><p>Латунь</p></li></ul><p>Див. <a href=\"/uk/catalog/zavisy\">завіси</a></p>";

        var clean = await _cleaner.CleanAsync(html, CancellationToken.None);

        Assert.Equal(html, clean.Html);
        Assert.Equal("Переваги\n\nТиха робота\nбез мастила\n\nСталь\nЛатунь\n\nДив. завіси", clean.Text);
    }

    [Fact]
    public async Task Clean_TakesPictureAddressesFromTheLibrary_AndRemovesOtherPictures()
    {
        var clean = await _cleaner.CleanAsync("<p>Фото</p>" +
            "<img src=\"https://example.com/x.jpg\" alt=\"Завіса\" width=\"800\" height=\"600\" onerror=\"x()\" data-media-file-id=\"20\">" +
            "<img src=\"https://example.com/b.jpg\"><img src=\"https://images-kedr.cdn.express/c.jpg\" data-media-file-id=\"99\">",
            CancellationToken.None);

        Assert.Equal("<p>Фото</p>" + Picture, clean.Html);
        Assert.Equal("Фото", clean.Text);
        Assert.Equal(clean, await _cleaner.CleanAsync(clean.Html, CancellationToken.None));
    }

    [Fact]
    public async Task Clean_RemovesScriptsHandlersStylesAndUnsafeLinks()
    {
        var clean = await _cleaner.CleanAsync("<div class=\"x\"><p style=\"color:red\" onclick=\"x()\">Текст" +
            "<script>alert(1)</script></p></div><a href=\"javascript:x\">посилання</a>", CancellationToken.None);

        Assert.Equal("<p>Текст</p><a>посилання</a>", clean.Html);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("<p></p>", "")]
    [InlineData("<p> <br></p><img src=\"https://example.com/b.jpg\">", "")]
    [InlineData(Picture, Picture)]
    public async Task Clean_IsEmpty_OnlyWithoutWordsAndPictures(string html, string expected)
        => Assert.Equal(expected, (await _cleaner.CleanAsync(html, CancellationToken.None)).Html);
}
