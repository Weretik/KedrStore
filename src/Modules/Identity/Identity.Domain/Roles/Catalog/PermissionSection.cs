namespace Identity.Domain.Roles.Catalog;

/// <summary>
/// One Admin section a role is given access to: its code, the menu group and title the role page shows, and the
/// actions it has endpoints for. Every section has <see cref="PermissionAction.View"/>.
/// </summary>
public sealed record PermissionSection(string Code, string Group, string Title, IReadOnlyList<PermissionAction> Actions)
{
    public bool Has(PermissionAction action) => Actions.Contains(action);
}
