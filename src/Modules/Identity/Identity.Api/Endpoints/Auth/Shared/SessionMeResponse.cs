using Identity.Application.Features.Auth.Shared;

namespace Identity.Api.Endpoints.Auth.Shared;

/// <param name="Permissions">Permission codes such as <c>catalog.products:edit</c> (spec identity/003 R-10).</param>
/// <param name="RoleTitle">Title of the user's strongest staff role from «Ролі та доступ», or null.</param>
public sealed record SessionMeResponse(
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    string? AvatarUrl,
    string? RoleTitle)
{
    public static SessionMeResponse From(SessionMeResult result) =>
        new(result.UserId, result.Email, result.FullName, result.Roles, result.Permissions, result.AvatarUrl,
            result.RoleTitle);
}
