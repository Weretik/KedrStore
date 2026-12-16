namespace Identity.Application.Abstractions.Roles;

/// <summary>
/// The permissions a set of roles gives (spec identity/003 R-6): every request's check asks it, so it serves a
/// short-lived copy; a role save drops it in this instance.
/// </summary>
public interface IRolePermissionsReader
{
    Task<StaffAccess> GetAsync(IEnumerable<string> roleKeys, CancellationToken cancellationToken);

    Task ForgetAsync(CancellationToken cancellationToken);
}
