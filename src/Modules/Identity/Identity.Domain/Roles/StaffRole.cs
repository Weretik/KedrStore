using BuildingBlocks.Domain.Abstractions;
using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Results;
using Identity.Domain.Roles.Catalog;

namespace Identity.Domain.Roles;

/// <summary>
/// A staff role and the permissions it gives (spec identity/003). The permissions change only through the root,
/// which keeps them closed (R-2: edit includes view, delete includes edit) and in catalog order. The locked roles
/// «Адміністратор» and «SEO-адмін» open every section, now and later, and cannot be changed or deleted (R-4); only
/// «SEO-адмін» changes SEO (spec identity/004).
/// </summary>
public sealed class StaffRole : BaseAuditableEntity<StaffRoleId>, IAggregateRoot
{
    public const int DescriptionMaxLength = 200;
    public const int KeyMaxLength = 64;
    private const string KeyPrefix = "role-";

    private List<string> _permissions = [];

    private StaffRole() { }

    /// <summary>The role name sessions carry as a claim (<c>AspNetRoles.Name</c>); never changes.</summary>
    public string Key { get; private set; } = null!;

    public RoleTitle Title { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public bool IsLocked { get; private set; }

    /// <summary>The stored permissions without the SEO changes, which a role saved before spec identity/004 may still hold.</summary>
    public IReadOnlyList<Permission> Permissions => StoredCodes.Select(Permission.FromStorage).ToArray();

    /// <summary>The codes the role actually gives: a locked role has a fixed set.</summary>
    public IReadOnlyList<string> EffectiveCodes => IsLocked ? StaffRoleDefaults.LockedCodes(Key) : StoredCodes;

    private string[] StoredCodes => _permissions.Where(PermissionCatalog.IsAssignable).ToArray();

    /// <summary>A key for a new role: claims keep it while the title changes.</summary>
    public static string NewKey() => KeyPrefix + Guid.NewGuid().ToString("N");

    public static DomainResult<StaffRole> Create(StaffRoleId id, string key, RoleTitle title, string? description,
        IEnumerable<Permission> permissions, DateTimeOffset now)
    {
        var text = description?.Trim() ?? string.Empty;
        if (text.Length > DescriptionMaxLength)
            return StaffRoleErrors.DescriptionTooLong();

        var role = new StaffRole { Id = id, Key = key, Title = title, Description = text, _permissions = Close(permissions) };
        role.MarkAsCreated(now);
        return role;
    }

    /// <summary>R-4: an administrator role, created once by the seeder.</summary>
    public static StaffRole CreateLocked(StaffRoleId id, string key, RoleTitle title, string description,
        DateTimeOffset now)
    {
        var role = new StaffRole { Id = id, Key = key, Title = title, Description = description, IsLocked = true };
        role.MarkAsCreated(now);
        return role;
    }

    /// <summary>R-2, R-3: sets the title, the description and the whole permission set (a target value).</summary>
    public DomainResult Change(RoleTitle title, string? description, IEnumerable<Permission> permissions,
        DateTimeOffset now)
    {
        if (IsLocked)
            return StaffRoleErrors.Locked();
        var text = description?.Trim() ?? string.Empty;
        if (text.Length > DescriptionMaxLength)
            return StaffRoleErrors.DescriptionTooLong();

        Title = title;
        Description = text;
        _permissions = Close(permissions);
        MarkAsUpdated(now);
        return DomainResult.Success();
    }

    /// <summary>R-4: a locked role stays.</summary>
    public DomainResult EnsureCanDelete() => IsLocked ? StaffRoleErrors.Locked() : DomainResult.Success();

    public bool Allows(Permission permission) => EffectiveCodes.Contains(permission.Code, StringComparer.Ordinal);

    /// <summary>R-2: adds the actions each section action includes, drops repeats and SEO changes, keeps catalog order.</summary>
    private static List<string> Close(IEnumerable<Permission> permissions)
    {
        var given = new HashSet<string>(permissions.Select(permission => permission.Code), StringComparer.Ordinal);
        var closed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var section in PermissionCatalog.Sections)
        {
            var ticked = section.Actions.Where(action => given.Contains(PermissionCatalog.CodeOf(section.Code, action)))
                .ToList();
            if (ticked.Count == 0)
                continue;
            var strongest = ticked.Max();
            foreach (var action in section.Actions.Where(action => action <= strongest))
                closed.Add(PermissionCatalog.CodeOf(section.Code, action));
        }

        foreach (var special in PermissionCatalog.Specials.Where(special => given.Contains(special.Code)))
            closed.Add(special.Code);

        return PermissionCatalog.AssignableCodes.Where(closed.Contains).ToList();
    }
}
