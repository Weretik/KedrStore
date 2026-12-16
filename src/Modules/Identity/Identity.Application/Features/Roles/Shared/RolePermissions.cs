using Identity.Domain.Roles;

namespace Identity.Application.Features.Roles.Shared;

internal static class RolePermissions
{
    /// <summary>R-1, R-3: every code must be in the catalog; the first unknown one is the error.</summary>
    public static DomainResult<IReadOnlyList<Permission>> Parse(IEnumerable<string> codes)
    {
        var permissions = new List<Permission>();
        foreach (var code in codes)
        {
            var permission = Permission.Create(code);
            if (permission.IsFailure)
                return DomainResult<IReadOnlyList<Permission>>.Failure(permission.Error!);
            permissions.Add(permission.Value);
        }

        return DomainResult<IReadOnlyList<Permission>>.Success(permissions);
    }
}
