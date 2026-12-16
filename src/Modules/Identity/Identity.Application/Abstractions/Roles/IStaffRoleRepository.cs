using Identity.Domain.Roles;

namespace Identity.Application.Abstractions.Roles;

/// <summary>
/// Staff roles for commands (spec identity/003). Add and Remove keep the role's sign-in name row with the role and
/// moving users only records the change: <see cref="SaveChangesAsync"/> commits everything once.
/// </summary>
public interface IStaffRoleRepository
{
    Task<StaffRole?> FindAsync(StaffRoleId id, CancellationToken cancellationToken);

    /// <summary>R-3: another role already has a title with this key.</summary>
    Task<bool> TitleTakenAsync(RoleTitle title, StaffRoleId? except, CancellationToken cancellationToken);

    void Add(StaffRole role);

    Task RemoveAsync(StaffRole role, CancellationToken cancellationToken);

    Task<int> CountUsersAsync(StaffRole role, CancellationToken cancellationToken);

    /// <summary>R-7: gives the users of <paramref name="from"/> the role <paramref name="to"/>; their sessions refresh.</summary>
    Task MoveUsersAsync(StaffRole from, StaffRole to, CancellationToken cancellationToken);

    /// <summary>The version the editing form read; a save over a newer version answers <see cref="RoleSaveOutcome.Stale"/>.</summary>
    void ExpectVersion(StaffRole role, uint version);

    Task<RoleSaveOutcome> SaveChangesAsync(CancellationToken cancellationToken);
}
