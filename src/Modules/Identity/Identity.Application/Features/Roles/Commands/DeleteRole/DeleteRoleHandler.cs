using Identity.Application.Abstractions.Roles;
using Identity.Domain.Roles;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Features.Roles.Commands.DeleteRole;

/// <summary>R-4, R-7: deletes a role; its users first get the replacement role, in the same save.</summary>
public sealed class DeleteRoleHandler(
    IStaffRoleRepository roles,
    IRolePermissionsReader permissions,
    ILogger<DeleteRoleHandler> logger)
    : ICommandHandler<DeleteRoleCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteRoleCommand command, CancellationToken cancellationToken)
    {
        var role = await roles.FindAsync(StaffRoleId.FromStorage(command.RoleId), cancellationToken);
        if (role is null)
            return StaffRoleErrors.NotFound().ToResult();
        var deletable = role.EnsureCanDelete();
        if (deletable.IsFailure)
            return deletable.ToResult();

        var users = await roles.CountUsersAsync(role, cancellationToken);
        if (users > 0)
        {
            if (command.ReplacementRoleId is not { } replacementId)
                return StaffRoleErrors.ReplacementRequired(users).ToResult();
            var replacement = replacementId == command.RoleId
                ? null
                : await roles.FindAsync(StaffRoleId.FromStorage(replacementId), cancellationToken);
            // An administrator role is given only on «Користувачі», where the actor is checked (spec identity/004 R-5).
            if (replacement is null || replacement.IsLocked)
                return StaffRoleErrors.ReplacementInvalid().ToResult();
            await roles.MoveUsersAsync(role, replacement, cancellationToken);
        }

        await roles.RemoveAsync(role, cancellationToken);
        if (await roles.SaveChangesAsync(cancellationToken) != RoleSaveOutcome.Saved)
            return Result.Conflict(RowVersions.ChangedMessage);
        await permissions.ForgetAsync(cancellationToken);
        logger.LogInformation("AUDIT: Staff role {RoleKey} «{Title}» deleted, {Users} users moved to {ReplacementId}",
            role.Key, role.Title.Text, users, command.ReplacementRoleId);
        return Result.Success();
    }
}
