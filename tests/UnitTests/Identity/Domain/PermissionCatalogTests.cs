using Identity.Contracts.Authorization;
using Identity.Domain.Roles;
using Identity.Domain.Roles.Catalog;

namespace UnitTests.Identity.Domain;

/// <summary>Spec identity/003 R-1, R-8: the catalog, the codes other modules use and the built-in defaults.</summary>
public sealed class PermissionCatalogTests
{
    [Fact]
    public void EverySection_HasView_AndUniqueCode()
    {
        Assert.All(PermissionCatalog.Sections, section => Assert.True(section.Has(PermissionAction.View)));
        Assert.Equal(PermissionCatalog.Sections.Count, PermissionCatalog.Sections.Select(s => s.Code).Distinct().Count());
    }

    [Fact]
    public void ContractCodes_MatchTheCatalog()
    {
        var sections = typeof(PermissionCodes.Sections).GetFields().Select(field => (string)field.GetValue(null)!);
        var specials = typeof(PermissionCodes.Specials).GetFields().Select(field => (string)field.GetValue(null)!);

        Assert.Equal(PermissionCatalog.Sections.Select(s => s.Code).Order(), sections.Order());
        Assert.Equal(PermissionCatalog.Specials.Select(s => s.Code).Order(), specials.Order());
    }

    [Fact]
    public void Manager_HasTodaysAccess()
    {
        var manager = StaffRoleDefaults.Manager;

        Assert.Contains("catalog.products:edit", manager);
        Assert.Contains("site.articles:delete", manager);
        Assert.Contains("extra.mobile-app", manager);
        Assert.Contains("extra.retail-prices", manager);
        Assert.Contains("work.tasks:delete", manager);
        Assert.DoesNotContain("catalog.media:delete", manager);
        Assert.DoesNotContain("extra.site-structure", manager);
        Assert.Contains("site.page-seo:view", manager);
        Assert.DoesNotContain(manager, PermissionCatalog.SeoCodes.Contains);
        Assert.DoesNotContain(manager, code => code.StartsWith("system.", StringComparison.Ordinal));
        Assert.DoesNotContain(manager, code => code.StartsWith("reports.", StringComparison.Ordinal));
        Assert.All(manager, code => Assert.True(PermissionCatalog.IsKnown(code)));
    }

    [Fact]
    public void Seo_IsManagerWithSiteStructure() =>
        Assert.Equal(StaffRoleDefaults.Manager.Append("extra.site-structure").Order(), StaffRoleDefaults.Seo.Order());

    [Fact]
    public void SeoCodes_AreKnown_AndNoRoleCanBeGivenThem()
    {
        Assert.All(PermissionCatalog.SeoCodes, code => Assert.True(PermissionCatalog.IsKnown(code)));
        Assert.All(PermissionCatalog.SeoCodes, code => Assert.False(PermissionCatalog.IsAssignable(code)));
        Assert.Equal(PermissionCatalog.AllCodes.Count,
            PermissionCatalog.AssignableCodes.Count + PermissionCatalog.SeoCodes.Count);
    }
}
