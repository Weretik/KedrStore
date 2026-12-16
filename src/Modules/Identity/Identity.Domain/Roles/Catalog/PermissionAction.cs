namespace Identity.Domain.Roles.Catalog;

/// <summary>What a role may do in a section (spec identity/003 R-1); each action includes the ones before it (R-2).</summary>
public enum PermissionAction
{
    View = 0,
    Edit = 1,
    Delete = 2,
}
