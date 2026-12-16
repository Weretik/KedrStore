using Identity.Application.Abstractions.Roles;
using Identity.Application.Features.Roles.Shared;
using Identity.Domain.Roles;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Roles;

namespace Identity.Infrastructure.Roles;

/// <summary>Role reads for the «Ролі та доступ» page: no tracking, user counts in one grouped query.</summary>
internal sealed class StaffRoleQueries(AppIdentityDbContext db) : IStaffRoleQueries
{
    public async Task<IReadOnlyList<StaffRoleDto>> ListAsync(CancellationToken cancellationToken) =>
        await ReadAsync(null, cancellationToken);

    public async Task<StaffRoleDto?> GetAsync(StaffRoleId id, CancellationToken cancellationToken) =>
        (await ReadAsync(id, cancellationToken)).FirstOrDefault();

    private async Task<IReadOnlyList<StaffRoleDto>> ReadAsync(StaffRoleId? id, CancellationToken cancellationToken)
    {
        var rows = await db.StaffRoles.AsNoTracking()
            .Where(role => id == null || role.Id == id)
            .Select(role => new { Role = role, Version = EF.Property<uint>(role, StaffRoleColumns.Version) })
            .ToListAsync(cancellationToken);
        var roleIds = rows.Select(row => row.Role.Id.Value).ToArray();
        var users = await db.UserRoles.AsNoTracking()
            .Where(link => roleIds.Contains(link.RoleId))
            .GroupBy(link => link.RoleId)
            .Select(group => new { RoleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.RoleId, group => group.Count, cancellationToken);

        return rows
            .OrderByDescending(row => row.Role.IsLocked)
            .ThenBy(row => row.Role.Title.Text, StringComparer.OrdinalIgnoreCase)
            .Select(row => new StaffRoleDto(row.Role.Id.Value, row.Role.Key, row.Role.Title.Text, row.Role.Description,
                row.Role.IsLocked, users.GetValueOrDefault(row.Role.Id.Value), row.Role.EffectiveCodes, row.Version))
            .ToList();
    }
}
