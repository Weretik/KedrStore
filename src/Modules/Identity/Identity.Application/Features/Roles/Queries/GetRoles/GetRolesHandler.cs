using Identity.Application.Abstractions.Roles;
using Identity.Application.Features.Roles.Shared;

namespace Identity.Application.Features.Roles.Queries.GetRoles;

public sealed class GetRolesHandler(IStaffRoleQueries roles)
    : IQueryHandler<GetRolesQuery, Result<IReadOnlyList<StaffRoleDto>>>
{
    public async ValueTask<Result<IReadOnlyList<StaffRoleDto>>> Handle(GetRolesQuery query,
        CancellationToken cancellationToken) =>
        Result.Success(await roles.ListAsync(cancellationToken));
}
