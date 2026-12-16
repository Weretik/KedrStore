using Identity.Application.Features.Roles.Shared;

namespace Identity.Application.Features.Roles.Commands.CreateRole;

/// <param name="CopyFromRoleId">A role whose permissions the new one starts with; none starts empty.</param>
public sealed record CreateRoleCommand(string Title, string? Description, Guid? CopyFromRoleId)
    : ICommand<Result<StaffRoleDto>>;
