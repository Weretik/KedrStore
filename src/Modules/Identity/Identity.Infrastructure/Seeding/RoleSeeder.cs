using Identity.Contracts.Authorization;
using Identity.Domain.Roles;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Seeding;
using Identity.Infrastructure.Persistence.Roles;
using Identity.Infrastructure.Persistence.Sessions;
using Identity.Infrastructure.Persistence.Users;

namespace Identity.Infrastructure.Seeding;

/// <summary>
/// Creates the sign-in roles and, once, the built-in staff roles: Admin, Seo and Manager (spec identity/003 R-8)
/// and SeoAdmin (spec identity/004). A staff role that exists is never changed here.
/// </summary>
public class RoleSeeder(
    RoleManager<AppRole> roleManager,
    AppIdentityDbContext db,
    ILogger<RoleSeeder> logger) : IIdentitySeeder
{
    public async Task SeedAsync(IServiceProvider _, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var roles = new List<AppRole>
        {
            new() { Name = RoleNames.Admin, Description = "Адміністратор системи", Scope = "system", IsSystemRole = true, AccessLevel = 100 },
            new() { Name = RoleNames.SeoAdmin, Description = "SEO-адміністратор", Scope = "system", IsSystemRole = true, AccessLevel = 100 },
            new() { Name = RoleNames.Seo, Description = "SEO-спеціаліст", Scope = "content", IsSystemRole = true, AccessLevel = 70 },
            new() { Name = RoleNames.Manager, Description = "Контент-менеджер", Scope = "content", IsSystemRole = true, AccessLevel = 50 },
            new() { Name = RoleNames.User, Description = "Звичайний користувач", Scope = "user", IsSystemRole = true, AccessLevel = 10 }
        };

        foreach (var role in roles)
        {
            var roleName = role.Name ?? throw new InvalidOperationException("Seed roles must have a name.");
            var exists = await roleManager.FindByNameAsync(roleName);
            if (exists != null) continue;

            role.NormalizedName = roleName.ToUpperInvariant();

            var result = await roleManager.CreateAsync(role);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                logger.LogError("Помилка при створенні ролі {Role}: {Errors}", role.Name, errors);
            }
            else
            {
                logger.LogInformation("Роль {Role} успішно створена", role.Name);
            }
        }

        await SeedStaffRolesAsync(cancellationToken);
    }

    private async Task SeedStaffRolesAsync(CancellationToken cancellationToken)
    {
        var existing = await db.StaffRoles.AsNoTracking().Select(role => role.Key).ToListAsync(cancellationToken);
        var now = TimeProvider.System.GetUtcNow();
        foreach (var (key, title, description, codes) in StaffRoleDefaults.All)
        {
            if (existing.Contains(key))
                continue;
            var signInRole = await roleManager.FindByNameAsync(key)
                             ?? throw new InvalidOperationException($"The sign-in role {key} was not created.");
            var id = StaffRoleId.FromStorage(signInRole.Id);
            var roleTitle = RoleTitle.Create(title).Value;
            var role = codes is null
                ? StaffRole.CreateLocked(id, key, roleTitle, description, now)
                : StaffRole.Create(id, key, roleTitle, description, codes.Select(Permission.FromStorage), now).Value;
            db.StaffRoles.Add(role);
            db.Entry(role).Property(StaffRoleColumns.TitleKey).CurrentValue = roleTitle.Key;
            logger.LogInformation("Staff role {Role} created with {Count} permissions", key, role.EffectiveCodes.Count);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
