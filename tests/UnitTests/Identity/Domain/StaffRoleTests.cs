using Identity.Domain.Roles;
using Identity.Domain.Roles.Catalog;

namespace UnitTests.Identity.Domain;

/// <summary>Spec identity/003 R-2, R-3, R-4.</summary>
public sealed class StaffRoleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static Permission P(string code) => Permission.Create(code).Value;

    private static StaffRole Storekeeper(params string[] codes) => StaffRole.Create(StaffRoleId.New(), "role-test",
        RoleTitle.Create("Склад").Value, "Комірники", codes.Select(P), Now).Value;

    [Fact]
    public void Delete_IncludesEditAndView()
    {
        var role = Storekeeper("catalog.categories:delete");

        Assert.Equal(["catalog.categories:view", "catalog.categories:edit", "catalog.categories:delete"],
            role.Permissions.Select(permission => permission.Code));
    }

    [Fact]
    public void Edit_IncludesView_AndRepeatsAreKeptOnce()
    {
        var role = Storekeeper("catalog.products:edit", "catalog.products:view", "extra.mobile-app");

        Assert.Equal(["catalog.products:view", "catalog.products:edit", "extra.mobile-app"],
            role.Permissions.Select(permission => permission.Code));
        Assert.True(role.Allows(P("catalog.products:view")));
        Assert.False(role.Allows(P("sales.orders:view")));
    }

    [Fact]
    public void Change_ReplacesTitleDescriptionAndPermissions()
    {
        var role = Storekeeper("catalog.products:view");

        var changed = role.Change(RoleTitle.Create("Комірник").Value, "  ", [P("sales.orders:view")], Now.AddHours(1));

        Assert.True(changed.IsSuccess);
        Assert.Equal("Комірник", role.Title.Text);
        Assert.Equal(string.Empty, role.Description);
        Assert.Equal(["sales.orders:view"], role.Permissions.Select(permission => permission.Code));
        Assert.Equal(Now.AddHours(1), role.UpdatedAt);
    }

    [Fact]
    public void LockedRole_AllowsEverything_AndCannotChangeOrBeDeleted()
    {
        var admin = StaffRole.CreateLocked(StaffRoleId.New(), "Admin", RoleTitle.Create("Адміністратор").Value,
            "Усі розділи", Now);

        Assert.All(PermissionCatalog.AllCodes, code => Assert.True(admin.Allows(P(code))));
        Assert.Equal(PermissionCatalog.AllCodes, admin.EffectiveCodes);
        Assert.Equal("Identity.StaffRole.Locked",
            admin.Change(RoleTitle.Create("Інша").Value, null, [], Now).Error!.Code);
        Assert.Equal("Identity.StaffRole.Locked", admin.EnsureCanDelete().Error!.Code);
    }

    [Fact]
    public void Description_IsLimited()
    {
        var created = StaffRole.Create(StaffRoleId.New(), "role-x", RoleTitle.Create("Склад").Value,
            new string('а', StaffRole.DescriptionMaxLength + 1), [], Now);

        Assert.Equal("Identity.StaffRole.DescriptionTooLong", created.Error!.Code);
    }

    [Theory]
    [InlineData("catalog.products:delete")]
    [InlineData("unknown:view")]
    [InlineData("extra.unknown")]
    [InlineData("")]
    public void Permission_OutsideCatalog_IsRefused(string code) => Assert.True(Permission.Create(code).IsFailure);

    [Fact]
    public void NewKey_IsStableAndNotABuiltInName()
    {
        var key = StaffRole.NewKey();

        Assert.StartsWith("role-", key);
        Assert.Equal(37, key.Length);
    }
}
