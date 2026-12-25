namespace Identity.Contracts.Authorization;

public static class RoleNames
{
    public const string Admin = "Admin";

    /// <summary>«SEO-адмін»: an administrator who alone edits SEO (spec identity/004).</summary>
    public const string SeoAdmin = "SeoAdmin";
    public const string User = "User";
    public const string Manager = "Manager";

    /// <summary>SEO specialist: the manager's access and the catalog structure of the site, without SEO changes.</summary>
    public const string Seo = "Seo";
    public const string Guest = "Guest";

    /// <summary>The locked administrator roles: own email and password, other administrators' accounts.</summary>
    public static readonly IReadOnlyList<string> Administrators = [Admin, SeoAdmin];

    public static readonly IReadOnlyList<string> All =
    [
        Admin,
        SeoAdmin,
        Seo,
        Manager,
        User,
        Guest
    ];
}
