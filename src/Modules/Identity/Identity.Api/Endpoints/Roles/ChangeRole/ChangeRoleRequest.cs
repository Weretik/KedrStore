namespace Identity.Api.Endpoints.Roles.ChangeRole;

/// <param name="Permissions">The whole set of codes the role must have; edit and delete add the actions they include.</param>
/// <param name="Version">The role's version from the list; a role saved since answers 409.</param>
public sealed record ChangeRoleRequest(string Title, string? Description, IReadOnlyList<string> Permissions, uint? Version);
