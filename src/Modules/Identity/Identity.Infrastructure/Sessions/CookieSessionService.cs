using Identity.Application.Abstractions.Roles;
using Identity.Application.Features.Auth.Shared;
using Identity.Infrastructure.Avatars;
using Identity.Infrastructure.Roles;
using Identity.Application.Features.Auth.Queries.SessionMe;
using Identity.Application.Abstractions.Accounts;
using Identity.Application.Abstractions.Sessions;
using Identity.Infrastructure.Persistence.Roles;
using Identity.Infrastructure.Persistence.Sessions;
using Identity.Infrastructure.Persistence.Users;

namespace Identity.Infrastructure.Sessions;

public sealed class CookieSessionService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    AvatarUrlBuilder avatarUrlBuilder,
    IRolePermissionsReader rolePermissions,
    StaffRoleDirectory staffRoles,
    ILogger<CookieSessionService> logger) : ICookieSessionService
{
    public async Task<SessionMeResult?> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("AUDIT: Cookie login failed: empty credentials");
            return null;
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            logger.LogWarning("AUDIT: Cookie login failed: user not found for email {Email}", email);
            return null;
        }

        var result = await signInManager.PasswordSignInAsync(user, password, isPersistent: true, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            logger.LogWarning("AUDIT: Cookie login failed for userId {UserId}; locked out: {IsLockedOut}", user.Id, result.IsLockedOut);
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        logger.LogInformation("AUDIT: Cookie login success for userId {UserId}", user.Id);
        var access = await rolePermissions.GetAsync(roles, cancellationToken);
        var staffRole = (await staffRoles.OfAsync(roles, cancellationToken)).FirstOrDefault();
        return new SessionMeResult(user.Id.ToString(), user.Email ?? string.Empty, user.FullName, roles.ToArray(),
            access.Codes.Order(StringComparer.Ordinal).ToArray(), avatarUrlBuilder.Build(user.AvatarPath),
            staffRole?.Title);
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await signInManager.SignOutAsync();
    }
}
