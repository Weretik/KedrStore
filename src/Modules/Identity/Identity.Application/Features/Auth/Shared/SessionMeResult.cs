namespace Identity.Application.Features.Auth.Shared;

/// <param name="Permissions">The permission codes the user's roles give (spec identity/003 R-10).</param>
/// <param name="RoleTitle">Title of the user's strongest staff role, or null for a user without one.</param>
public sealed record SessionMeResult(
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    string? AvatarUrl = null,
    string? RoleTitle = null);
