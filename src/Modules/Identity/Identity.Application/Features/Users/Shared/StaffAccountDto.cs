namespace Identity.Application.Features.Users.Shared;

/// <param name="Role">The staff role key (the sign-in role name).</param>
/// <param name="RoleTitle">The role's title on «Ролі та доступ».</param>
public sealed record StaffAccountDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    string RoleTitle,
    bool IsBlocked,
    string? AvatarUrl);
