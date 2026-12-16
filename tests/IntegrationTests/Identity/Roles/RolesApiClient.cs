using System.Net.Http.Json;
using System.Text.Json;
using IntegrationTests.Identity.Api;

namespace IntegrationTests.Identity.Roles;

/// <summary>An administrator's browser client for «Ролі та доступ» and the calls the role tests repeat.</summary>
internal static class RolesApiClient
{
    public const string RolesRoute = "/api/admin/roles";

    public static async Task<HttpClient> SignInAsync(IdentityApiFactory factory, string role)
    {
        var user = await factory.CreateUserAsync(role);
        var client = factory.CreateBrowserClient();
        await IdentityApiFactory.CookieLoginAsync(client, user.Email!);
        return client;
    }

    public static string UniqueTitle(string prefix)
    {
        var title = $"{prefix} {Guid.NewGuid():N}";
        return title[..Math.Min(title.Length, 40)];
    }

    public static async Task<JsonElement> CreateAsync(HttpClient admin, string title, Guid? copyFrom = null)
    {
        using var response = await admin.PostAsJsonAsync(RolesRoute, new { title, description = "", copyFromRoleId = copyFrom });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    public static Task<HttpResponseMessage> ChangeAsync(HttpClient admin, JsonElement role, params string[] permissions) =>
        admin.PutAsJsonAsync($"{RolesRoute}/{role.GetProperty("id").GetGuid()}", new
        {
            title = role.GetProperty("title").GetString(),
            description = "",
            permissions,
            version = role.GetProperty("version").GetUInt32(),
        });

    public static async Task<JsonElement> FindAsync(HttpClient admin, string key)
    {
        var roles = await admin.GetFromJsonAsync<JsonElement>(RolesRoute);
        return roles.EnumerateArray().Single(role => role.GetProperty("key").GetString() == key).Clone();
    }
}
