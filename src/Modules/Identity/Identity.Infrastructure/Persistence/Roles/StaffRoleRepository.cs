using BuildingBlocks.Infrastructure.Persistence;
using Identity.Application.Abstractions.Roles;
using Identity.Domain.Roles;
using Identity.Infrastructure.Persistence.Users;

namespace Identity.Infrastructure.Persistence.Roles;

/// <summary>
/// Staff roles with their <c>AspNetRoles</c> rows (spec identity/003). Nothing saves before
/// <see cref="SaveChangesAsync"/>, so a create, a change or a delete with moved users commits at once.
/// </summary>
internal sealed class StaffRoleRepository(AppIdentityDbContext db) : IStaffRoleRepository
{
    public Task<StaffRole?> FindAsync(StaffRoleId id, CancellationToken cancellationToken) =>
        db.StaffRoles.FirstOrDefaultAsync(role => role.Id == id, cancellationToken);

    public async Task<bool> TitleTakenAsync(RoleTitle title, StaffRoleId? except, CancellationToken cancellationToken)
    {
        var key = title.Key;
        return await db.StaffRoles.AsNoTracking()
            .Where(role => except == null || role.Id != except)
            .AnyAsync(role => EF.Property<string>(role, StaffRoleColumns.TitleKey) == key, cancellationToken);
    }

    public void Add(StaffRole role)
    {
        db.StaffRoles.Add(role);
        db.Roles.Add(new AppRole
        {
            Id = role.Id.Value,
            Name = role.Key,
            NormalizedName = role.Key.ToUpperInvariant(),
            Description = role.Title.Text,
            Scope = "staff",
            ConcurrencyStamp = Guid.NewGuid().ToString(),
        });
    }

    public async Task RemoveAsync(StaffRole role, CancellationToken cancellationToken)
    {
        db.StaffRoles.Remove(role);
        // Loaded, not a stub: the sign-in role row carries a concurrency stamp.
        if (await db.Roles.FindAsync([role.Id.Value], cancellationToken) is { } signInRole)
            db.Roles.Remove(signInRole);
    }

    public Task<int> CountUsersAsync(StaffRole role, CancellationToken cancellationToken) =>
        db.UserRoles.CountAsync(link => link.RoleId == role.Id.Value, cancellationToken);

    public async Task MoveUsersAsync(StaffRole from, StaffRole to, CancellationToken cancellationToken)
    {
        var links = await db.UserRoles.Where(link => link.RoleId == from.Id.Value).ToListAsync(cancellationToken);
        var userIds = links.Select(link => link.UserId).ToArray();
        var already = await db.UserRoles
            .Where(link => link.RoleId == to.Id.Value && userIds.Contains(link.UserId))
            .Select(link => link.UserId).ToListAsync(cancellationToken);
        db.UserRoles.RemoveRange(links);
        db.UserRoles.AddRange(userIds.Except(already).Select(userId => new AppUserRole { UserId = userId, RoleId = to.Id.Value }));

        // Sessions pick up the new role at their next stamp check, as after «Змінити роль».
        var users = await db.Users.Where(user => userIds.Contains(user.Id)).ToListAsync(cancellationToken);
        foreach (var user in users)
            user.SecurityStamp = Guid.NewGuid().ToString("N").ToUpperInvariant();
    }

    public void ExpectVersion(StaffRole role, uint version) =>
        db.Entry(role).Property(StaffRoleColumns.Version).OriginalValue = version;

    public async Task<RoleSaveOutcome> SaveChangesAsync(CancellationToken cancellationToken)
    {
        foreach (var entry in db.ChangeTracker.Entries<StaffRole>().Where(e => e.State is EntityState.Added or EntityState.Modified))
            entry.Property(StaffRoleColumns.TitleKey).CurrentValue = entry.Entity.Title.Key;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return RoleSaveOutcome.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return RoleSaveOutcome.Stale;
        }
        catch (DbUpdateException error) when (UniqueViolation.Is(error))
        {
            // The unique title index: another role took the title at the same moment (R-3).
            return RoleSaveOutcome.TitleTaken;
        }
    }
}
