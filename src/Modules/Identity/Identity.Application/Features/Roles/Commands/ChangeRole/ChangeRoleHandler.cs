using Identity.Application.Abstractions.Roles;
using Identity.Application.Features.Roles.Shared;
using Identity.Domain.Roles;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Features.Roles.Commands.ChangeRole;

/// <summary>R-2…R-4: sets a role's title, description and whole permission set; a stale form answers 409.</summary>
public sealed class ChangeRoleHandler(
    IStaffRoleRepository roles,
    IStaffRoleQueries queries,
    IRolePermissionsReader permissions,
    TimeProvider clock,
    ILogger<ChangeRoleHandler> logger)
    : ICommandHandler<ChangeRoleCommand, Result<StaffRoleDto>>
{
    public async ValueTask<Result<StaffRoleDto>> Handle(ChangeRoleCommand command, CancellationToken cancellationToken)
    {
        var id = StaffRoleId.FromStorage(command.RoleId);
        var role = await roles.FindAsync(id, cancellationToken);
        if (role is null)
            return StaffRoleErrors.NotFound().ToResult<StaffRoleDto>();
        if (role.IsLocked)
            return StaffRoleErrors.Locked().ToResult<StaffRoleDto>();

        var title = RoleTitle.Create(command.Title);
        if (title.IsFailure)
            return title.Error!.ToResult<StaffRoleDto>();
        var codes = RolePermissions.Parse(command.Permissions);
        if (codes.IsFailure)
            return codes.Error!.ToResult<StaffRoleDto>();
        if (await roles.TitleTakenAsync(title.Value, id, cancellationToken))
            return StaffRoleErrors.TitleTaken().ToResult<StaffRoleDto>();

        var changed = role.Change(title.Value, command.Description, codes.Value, clock.GetUtcNow());
        if (changed.IsFailure)
            return changed.Error!.ToResult<StaffRoleDto>();

        if (command.Version is { } version)
            roles.ExpectVersion(role, version);
        switch (await roles.SaveChangesAsync(cancellationToken))
        {
            case RoleSaveOutcome.Stale:
                return RowVersions.Changed<StaffRoleDto>();
            case RoleSaveOutcome.TitleTaken:
                return StaffRoleErrors.TitleTaken().ToResult<StaffRoleDto>();
        }

        await permissions.ForgetAsync(cancellationToken);
        logger.LogInformation("AUDIT: Staff role {RoleKey} changed: «{Title}», {Count} permissions", role.Key,
            role.Title.Text, role.Permissions.Count);
        return Result.Success((await queries.GetAsync(id, cancellationToken))!);
    }
}
