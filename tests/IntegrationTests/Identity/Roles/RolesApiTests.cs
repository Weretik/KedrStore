using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Identity.Contracts.Authorization;
using Identity.Domain.Roles.Catalog;
using IntegrationTests.Identity.Api;
using IntegrationTests.TestSupport.Database;
using static IntegrationTests.Identity.Roles.RolesApiClient;

namespace IntegrationTests.Identity.Roles;

/// <summary>Spec identity/003 over the real API and PostgreSQL: roles, their rights, and the check on endpoints.</summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class RolesApiTests(IdentityPostgresFixture fixture)
{
    [SkippableFact]
    public async Task Admin_SeesTheSeededRoles_LockedAdministratorsFirst_AndTheCatalog()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var admin = await SignInAsync(factory, RoleNames.Admin);

        var roles = await admin.GetFromJsonAsync<JsonElement>(RolesRoute);
        var locked = roles.EnumerateArray().TakeWhile(role => role.GetProperty("isLocked").GetBoolean())
            .Select(role => role.GetProperty("key").GetString());
        Assert.Equal([RoleNames.Admin, RoleNames.SeoAdmin], locked.Order());
        var manager = await FindAsync(admin, RoleNames.Manager);
        Assert.Contains("extra.mobile-app", manager.GetProperty("permissions").EnumerateArray().Select(c => c.GetString()));

        var catalog = await admin.GetFromJsonAsync<JsonElement>($"{RolesRoute}/catalog");
        Assert.True(catalog.GetProperty("groups").GetArrayLength() > 0);
    }

    /// <summary>Spec identity/004: an administrator gives «SEO-адмін»; only that account then holds the SEO changes.</summary>
    [SkippableFact]
    public async Task SeoAdministrator_HoldsTheSeoChanges_AndStaysAnAdministrator()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var admin = await SignInAsync(factory, RoleNames.Admin);
        var user = await factory.CreateUserAsync(RoleNames.Admin);
        using var given = await admin.PutAsJsonAsync($"/api/admin/users/{user.Id}/role", new { role = RoleNames.SeoAdmin });
        using var seoAdmin = await SignInAsync(factory, RoleNames.SeoAdmin);

        var seoCodes = await PermissionsAsync(seoAdmin);
        var adminCodes = await PermissionsAsync(admin);
        using var manage = await seoAdmin.PutAsJsonAsync($"/api/admin/users/{user.Id}/role", new { role = RoleNames.Admin });
        var role = await CreateAsync(admin, UniqueTitle("SEO"));
        using var reserved = await ChangeAsync(admin, role, "site.page-seo:edit");

        Assert.True(given.IsSuccessStatusCode);
        Assert.True(manage.IsSuccessStatusCode);
        Assert.Equal(PermissionCatalog.SeoCodes.Order(), seoCodes.Except(adminCodes).Order());
        Assert.Equal(HttpStatusCode.BadRequest, reserved.StatusCode);
    }

    private static async Task<string[]> PermissionsAsync(HttpClient client)
    {
        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/session/me");
        return me.GetProperty("permissions").EnumerateArray().Select(code => code.GetString()!).ToArray();
    }

    [SkippableFact]
    public async Task Manager_CannotOpenRoles()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var manager = await SignInAsync(factory, RoleNames.Manager);

        using var response = await manager.GetAsync(RolesRoute);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [SkippableFact]
    public async Task ANewRole_GivesItsUsersExactlyTheTickedRights()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var admin = await SignInAsync(factory, RoleNames.Admin);
        var role = await CreateAsync(admin, UniqueTitle("Перегляд людей"));
        var title = role.GetProperty("title").GetString();
        using var change = await ChangeAsync(admin, role, "system.users:view");
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        var key = role.GetProperty("key").GetString()!;

        using var viewer = await SignInAsync(factory, key);
        using var me = await viewer.GetFromJsonAsync<JsonDocument>("/api/auth/session/me");
        using var list = await viewer.GetAsync("/api/admin/users");
        using var create = await viewer.PostAsJsonAsync("/api/admin/users",
            new { email = "x@example.com", fullName = "Х", role = RoleNames.Manager, password = IdentityApiFactory.Password });
        using var profile = await viewer.GetAsync("/api/profile");

        Assert.Equal(["system.users:view"],
            me!.RootElement.GetProperty("permissions").EnumerateArray().Select(c => c.GetString()));
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        Assert.Equal(title, me.RootElement.GetProperty("roleTitle").GetString());
        using var profileBody = await profile.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.Equal(title, profileBody!.RootElement.GetProperty("roleTitle").GetString());
    }

    [SkippableFact]
    public async Task TheWorkReport_ReadsTheStaffList_ButNotTheUsersPage()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var admin = await SignInAsync(factory, RoleNames.Admin);
        var role = await CreateAsync(admin, UniqueTitle("Звіт роботи"));
        using var change = await ChangeAsync(admin, role, "system.work-report:view");
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);

        using var reader = await SignInAsync(factory, role.GetProperty("key").GetString()!);
        using var list = await reader.GetAsync("/api/admin/users");
        using var candidates = await reader.GetAsync("/api/admin/users/candidates?search=ab");

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, candidates.StatusCode);
    }

    [SkippableFact]
    public async Task Edit_BringsView_AndTheLockedAdministratorNeverChanges()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var admin = await SignInAsync(factory, RoleNames.Admin);
        var role = await CreateAsync(admin, UniqueTitle("Реквізити"));

        using var change = await ChangeAsync(admin, role, "system.requisites:edit");
        var changed = await change.Content.ReadFromJsonAsync<JsonElement>();
        using var locked = await ChangeAsync(admin, await FindAsync(admin, RoleNames.Admin), "overview:view");

        Assert.Equal(["system.requisites:view", "system.requisites:edit"],
            changed.GetProperty("permissions").EnumerateArray().Select(c => c.GetString()));
        Assert.Equal(HttpStatusCode.Forbidden, locked.StatusCode);
    }

    [SkippableFact]
    public async Task ATitleIsUnique_AndAStaleVersionIsRefused()
    {
        fixture.SkipIfUnavailable();
        await using var factory = new IdentityApiFactory(fixture);
        using var admin = await SignInAsync(factory, RoleNames.Admin);
        var title = UniqueTitle("Склад");
        var role = await CreateAsync(admin, title);

        using var duplicate = await admin.PostAsJsonAsync(RolesRoute, new { title = title.ToUpperInvariant(), description = "" });
        using var first = await ChangeAsync(admin, role, "overview:view");
        using var stale = await ChangeAsync(admin, role, "overview:view", "work.tasks:view");

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }
}
