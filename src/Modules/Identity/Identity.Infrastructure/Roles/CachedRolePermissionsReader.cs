using BuildingBlocks.Application.Caching;
using Identity.Application.Abstractions.Roles;
using Identity.Infrastructure.Persistence;

namespace Identity.Infrastructure.Roles;

/// <summary>
/// R-6: the permissions of every staff role, read in one query and kept for 60 seconds per instance (ADR-0016 read
/// cache); a role save in this instance drops the copy at once. A role key without a staff role (the site customer
/// role) gives nothing.
/// </summary>
internal sealed class CachedRolePermissionsReader(IServiceScopeFactory scopes, IReadCache cache) : IRolePermissionsReader
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(60);
    private const string Tag = "identity.staff-roles";

    private static readonly ReadCacheEntry Entry =
        ReadCacheEntry.Create("identity.staff-role-permissions", Tag, Lifetime);

    public async Task<StaffAccess> GetAsync(IEnumerable<string> roleKeys, CancellationToken cancellationToken)
    {
        var byKey = await cache.GetOrCreateAsync(Entry, LoadAsync, cancellationToken);

        var isStaff = false;
        var codes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in roleKeys)
        {
            if (!byKey.TryGetValue(key, out var roleCodes))
                continue;
            isStaff = true;
            codes.UnionWith(roleCodes);
        }

        return isStaff ? new StaffAccess(true, codes) : StaffAccess.None;
    }

    public Task ForgetAsync(CancellationToken cancellationToken) =>
        cache.InvalidateAsync(Tag, cancellationToken).AsTask();

    private async ValueTask<Dictionary<string, string[]>> LoadAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
        var roles = await db.StaffRoles.AsNoTracking().ToListAsync(cancellationToken);
        return roles.ToDictionary(role => role.Key, role => role.EffectiveCodes.ToArray(), StringComparer.Ordinal);
    }
}
