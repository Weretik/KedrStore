using Identity.Domain.Roles;

namespace UnitTests.Identity.Domain;

/// <summary>Spec identity/003 R-3.</summary>
public sealed class RoleTitleTests
{
    [Fact]
    public void Title_IsTrimmed_AndComparedWithoutCase()
    {
        var title = RoleTitle.Create("  Склад  ").Value;

        Assert.Equal("Склад", title.Text);
        Assert.Equal(RoleTitle.Create("СКЛАД").Value.Key, title.Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("А")]
    public void Title_NeedsTwoCharacters(string? text) => Assert.True(RoleTitle.Create(text).IsFailure);

    [Fact]
    public void Title_IsLimited() => Assert.True(RoleTitle.Create(new string('а', RoleTitle.MaxLength + 1)).IsFailure);
}
