using BuildingBlocks.Domain.Results;
using Identity.Domain.Roles.Catalog;

namespace Identity.Domain.Roles;

/// <summary>One permission of the catalog (spec identity/003 R-1): a section action or a special action.</summary>
public readonly record struct Permission
{
    private Permission(string code) => Code = code;

    public string Code { get; }

    /// <summary>A permission a role can be given; the SEO changes stay with «SEO-адмін» (spec identity/004 R-3).</summary>
    public static DomainResult<Permission> Create(string? code)
    {
        if (code is null || !PermissionCatalog.IsKnown(code))
            return StaffRoleErrors.UnknownPermission(code ?? string.Empty);
        return PermissionCatalog.IsAssignable(code) ? new Permission(code) : StaffRoleErrors.SeoReserved();
    }

    public static Permission Of(PermissionSection section, PermissionAction action) =>
        new(PermissionCatalog.CodeOf(section.Code, action));

    public static Permission FromStorage(string code) => new(code);

    public override string ToString() => Code;
}
