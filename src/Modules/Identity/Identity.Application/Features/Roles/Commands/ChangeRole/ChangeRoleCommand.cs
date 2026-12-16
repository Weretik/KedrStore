using Identity.Application.Features.Roles.Shared;

namespace Identity.Application.Features.Roles.Commands.ChangeRole;

/// <param name="Permissions">The whole permission set the role must have (a target value).</param>
/// <param name="Version">The version the form read; without it the save is not checked.</param>
public sealed record ChangeRoleCommand(
    Guid RoleId,
    string Title,
    string? Description,
    IReadOnlyList<string> Permissions,
    uint? Version) : ICommand<Result<StaffRoleDto>>;
