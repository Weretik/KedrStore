using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Identity.Contracts.Authorization;
using IntegrationTests.Identity.Api;
using IntegrationTests.TestSupport.Database;
using static IntegrationTests.Identity.Roles.RolesApiClient;

namespace IntegrationTests.Identity.Roles;

/// <summary>Spec identity/003: a role with users is deleted only with a replacement, and its users move to it.</summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class RoleDeletionApiTests(IdentityPostgresFixture fixture)
{
    [SkippableFact]
    public async Task ARoleWithUsers_NeedsAReplacement_ThenItsUsersMove()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var admin = await SignInAsync(factory, RoleNames.Admin);
        var role = await CreateAsync(admin, UniqueTitle("Тимчасова"));
        var id = role.GetProperty("id").GetGuid();
        var user = await factory.CreateUserAsync(role.GetProperty("key").GetString()!);
        var manager = await FindAsync(admin, RoleNames.Manager);

        var seoAdmin = await FindAsync(admin, RoleNames.SeoAdmin);

        using var refused = await admin.DeleteAsync($"{RolesRoute}/{id}");
        using var promoted = await admin.DeleteAsync($"{RolesRoute}/{id}?replacementRoleId={seoAdmin.GetProperty("id").GetGuid()}");
        using var deleted = await admin.DeleteAsync($"{RolesRoute}/{id}?replacementRoleId={manager.GetProperty("id").GetGuid()}");
        var users = await admin.GetFromJsonAsync<JsonElement>("/api/admin/users");

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, promoted.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var moved = users.EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == user.Id);
        Assert.Equal(RoleNames.Manager, moved.GetProperty("role").GetString());
    }

    [SkippableFact]
    public async Task TheAdministratorRole_CannotBeDeleted()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var admin = await SignInAsync(factory, RoleNames.Admin);
        var administrator = await FindAsync(admin, RoleNames.Admin);
        var manager = await FindAsync(admin, RoleNames.Manager);

        using var response = await admin.DeleteAsync(
            $"{RolesRoute}/{administrator.GetProperty("id").GetGuid()}?replacementRoleId={manager.GetProperty("id").GetGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
