namespace Identity.Api.Endpoints.Roles.CreateRole;

/// <param name="CopyFromRoleId">A role whose permissions the new role starts with; leave out for no permissions.</param>
public sealed record CreateRoleRequest(string Title, string? Description, Guid? CopyFromRoleId);
