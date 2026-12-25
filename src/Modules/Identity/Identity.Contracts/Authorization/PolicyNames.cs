namespace Identity.Contracts.Authorization;

/// <summary>
/// Named policies that are not a section permission (spec identity/003). Sections and special actions are put on
/// endpoints with <c>RequirePermission</c> and <c>RequireAnyPermission</c>.
/// </summary>
public static class PolicyNames
{
    /// <summary>The administrator roles («Адміністратор», «SEO-адмін»): own email and password of the administrator account.</summary>
    public const string RequireAdminRole = "RequireAdminRole";

    /// <summary>Any staff role, whatever its permissions: the staff member's own profile.</summary>
    public const string Staff = "Staff";
}
