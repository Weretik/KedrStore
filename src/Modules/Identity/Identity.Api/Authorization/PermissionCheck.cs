using BuildingBlocks.Api.Authorization;
using Identity.Application.Abstractions.Roles;

namespace Identity.Api.Authorization;

/// <summary>
/// Spec identity/003 R-5: whether a user's access passes an endpoint's requirement for a request's action. Pure, so
/// the rules are tested without a host.
/// </summary>
public static class PermissionCheck
{
    public static bool Passes(StaffAccess access, PermissionRequirement requirement, string action)
    {
        if (!access.IsStaff)
            return false;
        if (requirement.AnyOf.Count > 0)
            return requirement.AnyOf.Any(access.Has);
        if (requirement.Section is not { } section)
            return true;
        if (access.Has($"{section}:{action}"))
            return true;
        return action == PermissionActionMetadata.View &&
               requirement.Readers.Any(reader => access.Has($"{reader}:{PermissionActionMetadata.View}"));
    }
}
