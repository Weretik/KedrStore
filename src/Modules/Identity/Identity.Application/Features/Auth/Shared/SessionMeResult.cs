namespace Identity.Application.Features.Auth.Shared;

/// <param name="Permissions">The permission codes the user's roles give (spec identity/003 R-10).</param>
public sealed record SessionMeResult(
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    string? AvatarUrl = null);
