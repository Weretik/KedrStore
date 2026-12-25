using Identity.Application.Abstractions.Roles;
using Identity.Domain.Roles;
using Identity.Domain.Roles.Catalog;

namespace IntegrationTests.TestSupport.Api;

/// <summary>
/// API tests without a database: the built-in roles hold their seeded rights (spec identity/003 defaults), so a test
/// of an area with role <c>Manager</c> or <c>Seo</c> also proves the defaults keep their access. Any other role, such
/// as the site customer role <c>User</c>, is not staff.
/// </summary>
internal sealed class DefaultRolePermissionsReader : IRolePermissionsReader
{
    private static readonly Dictionary<string, HashSet<string>> ByKey = StaffRoleDefaults.All.ToDictionary(
        role => role.Key,
        role => new HashSet<string>(role.Codes ?? StaffRoleDefaults.LockedCodes(role.Key), StringComparer.Ordinal),
        StringComparer.Ordinal);

    public Task<StaffAccess> GetAsync(IEnumerable<string> roleKeys, CancellationToken cancellationToken)
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);
        var isStaff = false;
        foreach (var key in roleKeys)
        {
            if (!ByKey.TryGetValue(key, out var roleCodes))
                continue;
            isStaff = true;
            codes.UnionWith(roleCodes);
        }

        return Task.FromResult(isStaff ? new StaffAccess(true, codes) : StaffAccess.None);
    }

    public Task ForgetAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
