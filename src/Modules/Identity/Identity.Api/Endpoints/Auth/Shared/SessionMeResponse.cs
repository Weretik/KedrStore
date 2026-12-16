using Identity.Application.Features.Auth.Shared;

namespace Identity.Api.Endpoints.Auth.Shared;

/// <param name="Permissions">Permission codes such as <c>catalog.products:edit</c> (spec identity/003 R-10).</param>
public sealed record SessionMeResponse(
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    string? AvatarUrl)
{
    public static SessionMeResponse From(SessionMeResult result) =>
        new(result.UserId, result.Email, result.FullName, result.Roles, result.Permissions, result.AvatarUrl);
}
