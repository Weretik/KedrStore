using Ardalis.Result;
using Identity.Infrastructure.Roles;
using Identity.Contracts.Authorization;
using Identity.Infrastructure.Persistence.Roles;
using Identity.Infrastructure.Persistence.Sessions;
using Identity.Infrastructure.Persistence.Users;

namespace Identity.Infrastructure.Users;

/// <summary>
/// Finds the account an administrator edits on the Users page. Only managers can be edited;
/// an administrator account (including the acting one) is forbidden.
/// </summary>
public sealed class ManagedStaffResolver(UserManager<AppUser> userManager, StaffRoleDirectory staffRoles)
{
    public async Task<ManagedStaff> ResolveAsync(Guid userId)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return new ManagedStaff(null, Result.NotFound());
        }

        var roles = await staffRoles.OfAsync(await userManager.GetRolesAsync(user));
        if (roles.Count == 0)
        {
            return new ManagedStaff(null, Result.NotFound());
        }

        return roles.Any(role => role.IsLocked)
            ? new ManagedStaff(null, Result.Forbidden())
            : new ManagedStaff(user, Result.Success());
    }
}

public sealed record ManagedStaff(AppUser? User, Result Failure);
