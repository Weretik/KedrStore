using Identity.Domain.Roles.Catalog;

namespace Identity.Domain.Roles;

/// <summary>
/// The built-in roles and the access they had before roles became editable (spec identity/003 R-8). The seeder
/// creates them once; after that the Admin page owns their permissions.
/// </summary>
public static class StaffRoleDefaults
{
    public const string AdminKey = "Admin";
    public const string SeoKey = "Seo";
    public const string ManagerKey = "Manager";

    private static readonly HashSet<string> AdminOnlyGroups = new(["Звіти", "Система"], StringComparer.Ordinal);

    /// <summary>Every section outside «Звіти» and «Система», without media deletes; the mobile app and retail prices.</summary>
    public static IReadOnlyList<string> Manager { get; } =
    [
        .. PermissionCatalog.Sections
            .Where(section => !AdminOnlyGroups.Contains(section.Group))
            .SelectMany(section => section.Actions
                .Where(action => !(section.Code == "catalog.media" && action == PermissionAction.Delete))
                .Select(action => PermissionCatalog.CodeOf(section.Code, action))),
        "extra.mobile-app",
        "extra.retail-prices",
    ];

    /// <summary>The manager's access and the site structure (slugs, site names, category placement, attributes).</summary>
    public static IReadOnlyList<string> Seo { get; } = [.. Manager, "extra.site-structure"];

    public static IReadOnlyList<(string Key, string Title, string Description, IReadOnlyList<string>? Codes)> All { get; } =
    [
        (AdminKey, "Адміністратор", "Усі розділи, зокрема «Система». Не змінюється.", null),
        (SeoKey, "SEO-спеціаліст", "Тексти, адреси та SEO сайту", Seo),
        (ManagerKey, "Менеджер", "Клієнти, замовлення, товари", Manager),
    ];
}
