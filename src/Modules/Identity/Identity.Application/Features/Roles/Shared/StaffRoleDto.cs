namespace Identity.Application.Features.Roles.Shared;

/// <summary>A role on the «Ролі та доступ» page; <see cref="Permissions"/> are the codes it gives (all for the locked role).</summary>
public sealed record StaffRoleDto(
    Guid Id,
    string Key,
    string Title,
    string Description,
    bool IsLocked,
    int UserCount,
    IReadOnlyList<string> Permissions,
    uint Version);
