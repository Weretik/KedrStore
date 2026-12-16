using BuildingBlocks.Domain.Results;
using Identity.Domain.Roles.Catalog;

namespace Identity.Domain.Roles;

/// <summary>One permission of the catalog (spec identity/003 R-1): a section action or a special action.</summary>
public readonly record struct Permission
{
    private Permission(string code) => Code = code;

    public string Code { get; }

    public static DomainResult<Permission> Create(string? code) =>
        code is not null && PermissionCatalog.IsKnown(code)
            ? new Permission(code)
            : StaffRoleErrors.UnknownPermission(code ?? string.Empty);

    public static Permission Of(PermissionSection section, PermissionAction action) =>
        new(PermissionCatalog.CodeOf(section.Code, action));

    public static Permission FromStorage(string code) => new(code);

    public override string ToString() => Code;
}
