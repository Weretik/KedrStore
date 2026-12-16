using Identity.Application.Features.Roles.Shared;

namespace Identity.Application.Features.Roles.Queries.GetRoles;

public sealed record GetRolesQuery : IQuery<Result<IReadOnlyList<StaffRoleDto>>>;
