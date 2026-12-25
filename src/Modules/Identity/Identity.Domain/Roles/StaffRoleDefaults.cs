using Identity.Domain.Roles.Catalog;

namespace Identity.Domain.Roles;

/// <summary>
/// The built-in roles and the access they had before roles became editable (spec identity/003 R-8). The seeder
/// creates them once; after that the Admin page owns their permissions.
/// </summary>
public static class StaffRoleDefaults
{
    public const string AdminKey = "Admin";
    public const string SeoAdminKey = "SeoAdmin";
    public const string SeoKey = "Seo";
    public const string ManagerKey = "Manager";

    private static readonly HashSet<string> AdminOnlyGroups = new(["Звіти", "Система"], StringComparer.Ordinal);

    /// <summary>Every section outside «Звіти» and «Система», without media deletes and SEO changes; the mobile app and retail prices.</summary>
    public static IReadOnlyList<string> Manager { get; } =
    [
        .. PermissionCatalog.Sections
            .Where(section => !AdminOnlyGroups.Contains(section.Group))
            .SelectMany(section => section.Actions
                .Where(action => !(section.Code == "catalog.media" && action == PermissionAction.Delete))
                .Select(action => PermissionCatalog.CodeOf(section.Code, action)))
            .Where(PermissionCatalog.IsAssignable),
        "extra.mobile-app",
        "extra.retail-prices",
    ];

    /// <summary>The manager's access and the site structure (site names, category placement, attributes).</summary>
    public static IReadOnlyList<string> Seo { get; } = [.. Manager, "extra.site-structure"];

    /// <summary>Spec identity/004 R-1, R-2: «SEO-адмін» holds every code, «Адміністратор» all but the SEO changes.</summary>
    public static IReadOnlyList<string> LockedCodes(string key) =>
        key == SeoAdminKey ? PermissionCatalog.AllCodes : PermissionCatalog.AssignableCodes;

    public static IReadOnlyList<(string Key, string Title, string Description, IReadOnlyList<string>? Codes)> All { get; } =
    [
        (AdminKey, "Адміністратор", "Усі розділи, зокрема «Система»; SEO лише перегляд. Не змінюється.", null),
        (SeoAdminKey, "SEO-адмін", "Усі розділи та зміни SEO. Не змінюється.", null),
        (SeoKey, "SEO-спеціаліст", "Тексти та структура каталогу на сайті", Seo),
        (ManagerKey, "Менеджер", "Клієнти, замовлення, товари", Manager),
    ];
}
