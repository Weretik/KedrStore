using BuildingBlocks.Application.Text;
using Ardalis.Result;
using Identity.Application.Features.Users.Shared;
using Identity.Application.Abstractions.Accounts;
using Identity.Application.Abstractions.Sessions;
using Identity.Contracts.Authorization;
using Identity.Infrastructure.Avatars;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Roles;
using Identity.Infrastructure.Persistence.Sessions;
using Identity.Infrastructure.Persistence.Users;
using Identity.Infrastructure.Roles;
using Identity.Infrastructure.Sessions;

namespace Identity.Infrastructure.Users;

public sealed class StaffAccountService(
    AppIdentityDbContext dbContext,
    UserManager<AppUser> userManager,
    RefreshSessionStore refreshSessionStore,
    ManagedStaffResolver managedStaffResolver,
    StaffRoleDirectory staffRoles,
    AvatarUrlBuilder avatarUrlBuilder,
    IHttpContextAccessor httpContextAccessor,
    ILogger<StaffAccountService> logger) : IStaffAccountService
{
    private const int CandidateLimit = 20;

    public async Task<IReadOnlyList<StaffAccountDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var roles = await staffRoles.AllAsync(cancellationToken);
        var keys = roles.Select(role => role.Key).ToArray();
        var rows = await (
                from user in dbContext.Users
                join userRole in dbContext.UserRoles on user.Id equals userRole.UserId
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                where keys.Contains(role.Name!)
                orderby user.Email
                select new { user.Id, user.Email, user.FullName, Role = role.Name!, user.LockoutEnd, user.AvatarPath })
            .ToListAsync(cancellationToken);

        // A user with several staff roles is listed once, with the strongest role (the locked one, then by title).
        return rows
            .GroupBy(x => x.Id)
            .Select(group => group.OrderBy(x => IndexOfRole(roles, x.Role)).First())
            .Select(x => new StaffAccountDto(x.Id, x.Email ?? string.Empty, x.FullName, x.Role, TitleOf(roles, x.Role),
                x.LockoutEnd > now, avatarUrlBuilder.Build(x.AvatarPath)))
            .ToList();
    }

    public async Task<Result<StaffAccountDto>> CreateAsync(
        string email,
        string fullName,
        string role,
        string password,
        CancellationToken cancellationToken = default)
    {
        var roleCheck = await CheckAssignableAsync(role, cancellationToken);
        if (roleCheck.Failure is { } refused)
        {
            return refused;
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return Result.Conflict("A user with this email already exists.");
        }

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName.Trim(),
            EmailConfirmed = true,
            LockoutEnabled = true
        };

        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return Invalid(created);
        }

        var assigned = await userManager.AddToRoleAsync(user, role);
        if (!assigned.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return Invalid(assigned);
        }

        logger.LogInformation("AUDIT: Staff account {UserId} created with role {Role} by {ActorId}", user.Id, role, CurrentUserId());
        return Result.Success(new StaffAccountDto(user.Id, email, user.FullName, role, roleCheck.Title, IsBlocked: false,
            AvatarUrl: null));
    }

    public async Task<IReadOnlyList<StaffCandidateDto>> SearchCandidatesAsync(
        string search,
        CancellationToken cancellationToken = default)
    {
        var keys = (await staffRoles.AllAsync(cancellationToken)).Select(role => role.Key).ToArray();
        var staffUserIds =
            from userRole in dbContext.UserRoles
            join role in dbContext.Roles on userRole.RoleId equals role.Id
            where keys.Contains(role.Name!)
            select userRole.UserId;
        var customerUserIds =
            from userRole in dbContext.UserRoles
            join role in dbContext.Roles on userRole.RoleId equals role.Id
            where role.Name == RoleNames.User
            select userRole.UserId;

        var users = dbContext.Users.AsNoTracking().Where(user => !staffUserIds.Contains(user.Id));
        // Database rules 2.1: every word must match the email or the name; trigram indexes serve ILIKE.
        foreach (var pattern in SearchWords.Patterns(search))
            users = users.Where(user => EF.Functions.ILike(user.Email!, pattern, SearchWords.EscapeCharacter) ||
                                        EF.Functions.ILike(user.FullName, pattern, SearchWords.EscapeCharacter));

        return await users
            .OrderBy(user => user.Email)
            .Take(CandidateLimit)
            .Select(user => new StaffCandidateDto(
                user.Id,
                user.Email ?? string.Empty,
                user.FullName,
                customerUserIds.Contains(user.Id)))
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<StaffAccountDto>> GrantAccessAsync(
        Guid userId,
        string fullName,
        string role,
        string password,
        CancellationToken cancellationToken = default)
    {
        var roleCheck = await CheckAssignableAsync(role, cancellationToken);
        if (roleCheck.Failure is { } refused)
        {
            return refused;
        }

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.NotFound();
        }

        var roles = await userManager.GetRolesAsync(user);
        if ((await staffRoles.OfAsync(roles, cancellationToken)).Count > 0)
        {
            return Result.Conflict("Цей обліковий запис вже має доступ працівника.");
        }

        user.FullName = fullName.Trim();
        user.EmailConfirmed = true;
        user.LockoutEnabled = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            return Invalid(updated);
        }

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await userManager.ResetPasswordAsync(user, resetToken, password);
        if (!reset.Succeeded)
        {
            return Invalid(reset);
        }

        // The customer role stays: the same person can still order on the site.
        var assigned = await userManager.AddToRoleAsync(user, role);
        if (!assigned.Succeeded)
        {
            return Invalid(assigned);
        }

        // Old customer sessions end, so the next sign-in carries the staff role.
        await refreshSessionStore.RevokeAllActiveByUserAsync(user.Id, DateTimeOffset.UtcNow, "StaffAccessGranted", cancellationToken);
        logger.LogInformation("AUDIT: Existing account {UserId} given staff role {Role} by {ActorId}", user.Id, role, CurrentUserId());
        return Result.Success(new StaffAccountDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            role,
            roleCheck.Title,
            IsBlocked: false,
            avatarUrlBuilder.Build(user.AvatarPath)));
    }

    public async Task<Result> ChangeRoleAsync(Guid userId, string role, CancellationToken cancellationToken = default)
    {
        if (userId == CurrentUserId())
        {
            return SelfChangeRejected("Не можна змінити власну роль.");
        }

        var roleCheck = await CheckAssignableAsync(role, cancellationToken);
        if (roleCheck.Failure is { } refused)
        {
            return refused;
        }

        var user = await FindStaffAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result.NotFound();
        }

        var currentStaffRoles = await staffRoles.OfAsync(await userManager.GetRolesAsync(user), cancellationToken);
        if (currentStaffRoles.Any(current => current.IsLocked) && !ActorIsAdministrator())
        {
            return Result.Forbidden();
        }

        var currentRoles = currentStaffRoles.Select(current => current.Key).ToArray();
        var removed = await userManager.RemoveFromRolesAsync(user, currentRoles);
        var added = removed.Succeeded ? await userManager.AddToRoleAsync(user, role) : removed;
        if (!added.Succeeded)
        {
            return Invalid(added);
        }

        // Ends cookie sessions at the next stamp check, so the new role applies everywhere.
        await userManager.UpdateSecurityStampAsync(user);
        logger.LogInformation("AUDIT: Staff account {UserId} role set to {Role} by {ActorId}", userId, role, CurrentUserId());
        return Result.Success();
    }

    public async Task<Result> SetBlockedAsync(Guid userId, bool blocked, CancellationToken cancellationToken = default)
    {
        if (blocked && userId == CurrentUserId())
        {
            return SelfChangeRejected("Не можна заблокувати власний обліковий запис.");
        }

        var user = await FindStaffAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result.NotFound();
        }

        if (blocked)
        {
            await userManager.SetLockoutEnabledAsync(user, true);
            await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            await userManager.UpdateSecurityStampAsync(user);
            await refreshSessionStore.RevokeAllActiveByUserAsync(user.Id, DateTimeOffset.UtcNow, "Blocked", cancellationToken);
        }
        else
        {
            await userManager.SetLockoutEndDateAsync(user, null);
            await userManager.ResetAccessFailedCountAsync(user);
        }

        logger.LogInformation("AUDIT: Staff account {UserId} blocked={Blocked} by {ActorId}", userId, blocked, CurrentUserId());
        return Result.Success();
    }

    public async Task<Result> SetPasswordAsync(Guid userId, string password, CancellationToken cancellationToken = default)
    {
        // Only managers' passwords are set here; an administrator changes their own in the profile.
        var target = await managedStaffResolver.ResolveAsync(userId);
        if (target.User is not { } user)
        {
            return target.Failure;
        }

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var reset = await userManager.ResetPasswordAsync(user, resetToken, password);
        if (!reset.Succeeded)
        {
            return Invalid(reset);
        }

        // The reset changed the security stamp; refresh sessions end now too.
        await refreshSessionStore.RevokeAllActiveByUserAsync(user.Id, DateTimeOffset.UtcNow, "PasswordReset", cancellationToken);
        logger.LogInformation("AUDIT: Staff account {UserId} password set by {ActorId}", userId, CurrentUserId());
        return Result.Success();
    }

    private async Task<AppUser?> FindStaffAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return (await staffRoles.OfAsync(roles, cancellationToken)).Count > 0 ? user : null;
    }

    /// <summary>
    /// Spec identity/003 R-9: the role must be a stored staff role, and only an administrator may give an
    /// administrator role.
    /// </summary>
    private async Task<(Result? Failure, string Title)> CheckAssignableAsync(string role, CancellationToken cancellationToken)
    {
        var entry = await staffRoles.FindAsync(role, cancellationToken);
        if (entry is null)
        {
            return (Result.Invalid(new ValidationError("role", "Такої ролі немає.", null, ValidationSeverity.Error)), string.Empty);
        }

        return entry.IsLocked && !ActorIsAdministrator() ? (Result.Forbidden(), entry.Title) : (null, entry.Title);
    }

    private bool ActorIsAdministrator() =>
        httpContextAccessor.HttpContext?.User is { } actor && RoleNames.Administrators.Any(actor.IsInRole);

    private Guid? CurrentUserId() =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static int IndexOfRole(IReadOnlyList<StaffRoleEntry> roles, string role)
    {
        for (var i = 0; i < roles.Count; i++)
        {
            if (roles[i].Key == role)
            {
                return i;
            }
        }

        return int.MaxValue;
    }

    private static string TitleOf(IReadOnlyList<StaffRoleEntry> roles, string role) =>
        roles.FirstOrDefault(entry => entry.Key == role)?.Title ?? role;

    private static Result SelfChangeRejected(string message) =>
        Result.Invalid(new ValidationError(message));

    private static Result Invalid(IdentityResult result) =>
        Result.Invalid(result.Errors.Select(error => new ValidationError(error.Description)).ToList());
}
