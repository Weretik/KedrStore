using Identity.Application.Features.Profile.Shared;
namespace Identity.Api.Endpoints.Profile.GetMyProfile;

public sealed record ProfileResponse(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    string RoleTitle,
    string? AvatarUrl)
{
    public static ProfileResponse From(ProfileDto dto) =>
        new(dto.Id, dto.Email, dto.FullName, dto.Role, dto.RoleTitle, dto.AvatarUrl);
}
