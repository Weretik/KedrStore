namespace Identity.Application.Features.Roles.Commands.DeleteRole;

/// <param name="ReplacementRoleId">The role the deleted role's users get; needed only when it has users.</param>
public sealed record DeleteRoleCommand(Guid RoleId, Guid? ReplacementRoleId) : ICommand<Result>;
