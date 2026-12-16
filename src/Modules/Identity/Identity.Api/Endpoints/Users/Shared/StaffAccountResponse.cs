using Identity.Application.Features.Users.Shared;
namespace Identity.Api.Endpoints.Users.Shared;

/// <param name="Role">The staff role key.</param>
/// <param name="RoleTitle">The role's title on «Ролі та доступ».</param>
public sealed record StaffAccountResponse(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    string RoleTitle,
    bool IsBlocked,
    string? AvatarUrl)
{
    public static StaffAccountResponse From(StaffAccountDto dto) =>
        new(dto.Id, dto.Email, dto.FullName, dto.Role, dto.RoleTitle, dto.IsBlocked, dto.AvatarUrl);
}
