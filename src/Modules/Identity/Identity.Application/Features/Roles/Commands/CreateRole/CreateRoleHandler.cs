using Identity.Application.Abstractions.Roles;
using Identity.Application.Features.Roles.Shared;
using Identity.Domain.Roles;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Features.Roles.Commands.CreateRole;

/// <summary>R-3: a new role with a unique title, empty or with the permissions of another role; a repeat answers 409.</summary>
public sealed class CreateRoleHandler(
    IStaffRoleRepository roles,
    IStaffRoleQueries queries,
    IRolePermissionsReader permissions,
    TimeProvider clock,
    ILogger<CreateRoleHandler> logger)
    : ICommandHandler<CreateRoleCommand, Result<StaffRoleDto>>
{
    public async ValueTask<Result<StaffRoleDto>> Handle(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var title = RoleTitle.Create(command.Title);
        if (title.IsFailure)
            return title.Error!.ToResult<StaffRoleDto>();
        if (await roles.TitleTakenAsync(title.Value, null, cancellationToken))
            return StaffRoleErrors.TitleTaken().ToResult<StaffRoleDto>();

        IEnumerable<Permission> start = [];
        if (command.CopyFromRoleId is { } sourceId)
        {
            var source = await roles.FindAsync(StaffRoleId.FromStorage(sourceId), cancellationToken);
            if (source is null)
                return StaffRoleErrors.NotFound().ToResult<StaffRoleDto>();
            start = source.EffectiveCodes.Select(Permission.FromStorage);
        }

        var created = StaffRole.Create(StaffRoleId.New(), StaffRole.NewKey(), title.Value, command.Description, start,
            clock.GetUtcNow());
        if (created.IsFailure)
            return created.Error!.ToResult<StaffRoleDto>();

        roles.Add(created.Value);
        if (await roles.SaveChangesAsync(cancellationToken) == RoleSaveOutcome.TitleTaken)
            return StaffRoleErrors.TitleTaken().ToResult<StaffRoleDto>();

        await permissions.ForgetAsync(cancellationToken);
        logger.LogInformation("AUDIT: Staff role {RoleKey} «{Title}» created", created.Value.Key, created.Value.Title.Text);
        return Result.Success((await queries.GetAsync(created.Value.Id, cancellationToken))!);
    }
}
