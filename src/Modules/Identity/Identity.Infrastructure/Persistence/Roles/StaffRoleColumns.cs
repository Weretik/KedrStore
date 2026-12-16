namespace Identity.Infrastructure.Persistence.Roles;

/// <summary>Shadow columns and fields of <c>StaffRoles</c> that queries and the repository name.</summary>
internal static class StaffRoleColumns
{
    /// <summary>The title in upper case; the unique index of R-3. The repository keeps it in step with the title.</summary>
    public const string TitleKey = "TitleKey";

    /// <summary>PostgreSQL <c>xmin</c>, the row version of the edit form.</summary>
    public const string Version = "xmin";

    public const string PermissionsField = "_permissions";
}
