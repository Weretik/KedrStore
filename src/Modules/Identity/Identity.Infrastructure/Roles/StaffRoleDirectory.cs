using Identity.Domain.Roles;
using Identity.Infrastructure.Persistence;

namespace Identity.Infrastructure.Roles;

/// <summary>
/// The stored staff roles for the account services (spec identity/003): which sign-in role names are staff roles,
/// their titles and order. Read once per request scope; the table holds a handful of rows.
/// </summary>
public sealed class StaffRoleDirectory(AppIdentityDbContext db)
{
    private IReadOnlyList<StaffRoleEntry>? _entries;

    /// <summary>The locked role first, then by title.</summary>
    public async Task<IReadOnlyList<StaffRoleEntry>> AllAsync(CancellationToken cancellationToken = default)
    {
        if (_entries is not null)
            return _entries;
        var roles = await db.StaffRoles.AsNoTracking().ToListAsync(cancellationToken);
        _entries = roles
            .OrderByDescending(role => role.IsLocked)
            .ThenBy(role => role.Title.Text, StringComparer.OrdinalIgnoreCase)
            .Select(role => new StaffRoleEntry(role.Key, role.Title.Text, role.IsLocked))
            .ToList();
        return _entries;
    }

    public async Task<StaffRoleEntry?> FindAsync(string key, CancellationToken cancellationToken = default) =>
        (await AllAsync(cancellationToken)).FirstOrDefault(entry => entry.Key == key);

    /// <summary>The user's staff roles among their sign-in roles, strongest first.</summary>
    public async Task<IReadOnlyList<StaffRoleEntry>> OfAsync(IEnumerable<string> roleNames,
        CancellationToken cancellationToken = default)
    {
        var names = roleNames.ToHashSet(StringComparer.Ordinal);
        return (await AllAsync(cancellationToken)).Where(entry => names.Contains(entry.Key)).ToList();
    }
}

/// <param name="IsLocked">The administrator role (R-4).</param>
public sealed record StaffRoleEntry(string Key, string Title, bool IsLocked);
