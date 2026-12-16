using BuildingBlocks.Api.Authorization;
using Identity.Api.Authorization;
using Identity.Application.Abstractions.Roles;
using Identity.Contracts.Authorization;

namespace UnitTests.Identity.Api;

/// <summary>Spec identity/003 R-5: a section is checked with the request's action, a reader section gives only view.</summary>
public sealed class PermissionCheckTests
{
    private static readonly PermissionRequirement Products = PermissionRequirement.ForSection(
        PermissionCodes.Sections.CatalogProducts, [PermissionCodes.Sections.CatalogShowcase]);

    private static StaffAccess Staff(params string[] codes) => new(true, new HashSet<string>(codes));

    [Theory]
    [InlineData("view", true)]
    [InlineData("edit", true)]
    [InlineData("delete", false)]
    public void Section_PassesOnlyTheActionsTheRoleHolds(string action, bool passes)
        => Assert.Equal(passes, PermissionCheck.Passes(
            Staff("catalog.products:view", "catalog.products:edit"), Products, action));

    [Theory]
    [InlineData("view", true)]
    [InlineData("edit", false)]
    public void ReaderSection_GivesViewOnly(string action, bool passes)
        => Assert.Equal(passes, PermissionCheck.Passes(Staff("catalog.showcase:view"), Products, action));

    [Fact]
    public void NotStaff_NeverPasses()
        => Assert.False(PermissionCheck.Passes(StaffAccess.None, PermissionRequirement.ForStaff(), "view"));

    [Fact]
    public void StaffRequirement_PassesAnyStaffRole_EvenWithoutRights()
        => Assert.True(PermissionCheck.Passes(Staff(), PermissionRequirement.ForStaff(), "edit"));

    [Theory]
    [InlineData(PermissionCodes.Specials.SiteStructure, true)]
    [InlineData("catalog.products:edit", false)]
    public void AnyOf_NeedsOneOfTheCodes_WhateverTheAction(string held, bool passes)
        => Assert.Equal(passes, PermissionCheck.Passes(Staff(held),
            PermissionRequirement.ForAnyOf([PermissionCodes.Specials.SiteStructure]), "delete"));
}
