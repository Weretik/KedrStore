using Identity.Application.Features.Roles.Shared;
using Identity.Domain.Roles;

namespace Identity.Application.Abstractions.Roles;

/// <summary>Reads of staff roles straight into DTOs, with user counts and row versions.</summary>
public interface IStaffRoleQueries
{
    /// <summary>The locked role first, then by title.</summary>
    Task<IReadOnlyList<StaffRoleDto>> ListAsync(CancellationToken cancellationToken);

    Task<StaffRoleDto?> GetAsync(StaffRoleId id, CancellationToken cancellationToken);
}
