namespace Identity.Domain.Roles.Catalog;

/// <summary>
/// Every permission a role can hold (spec identity/003, «Permission catalog»), in the order of the Admin menu. The
/// codes match <c>Identity.Contracts.Authorization.PermissionCodes</c>, which other modules put on their endpoints.
/// </summary>
public static class PermissionCatalog
{
    private static readonly PermissionAction[] ViewOnly = [PermissionAction.View];
    private static readonly PermissionAction[] ViewEdit = [PermissionAction.View, PermissionAction.Edit];
    private static readonly PermissionAction[] All = [PermissionAction.View, PermissionAction.Edit, PermissionAction.Delete];

    public static IReadOnlyList<PermissionSection> Sections { get; } =
    [
        new("overview", "Огляд", "Огляд", ViewOnly),
        new("sales.orders", "Продаж", "Замовлення", All),
        new("sales.history", "Продаж", "Історія замовлень", ViewEdit),
        new("sales.site-orders", "Продаж", "Замовлення з сайту", ViewEdit),
        new("sales.customers", "Продаж", "Клієнти", ViewEdit),
        new("catalog.products", "Каталог", "Товари", ViewEdit),
        new("catalog.showcase", "Каталог", "Моделі, перевірка, ознаки", ViewEdit),
        new("catalog.categories", "Каталог", "Категорії", All),
        new("catalog.price-types", "Каталог", "Типи цін", ViewEdit),
        new("catalog.warehouses", "Каталог", "Склади", ViewEdit),
        new("catalog.media", "Каталог", "Медіа", All),
        new("site.home", "Сайт", "Головна сторінка", All),
        new("site.wholesale", "Сайт", "Співпраця", ViewEdit),
        new("site.articles", "Сайт", "Статті", All),
        new("site.contacts", "Сайт", "Контакти", ViewEdit),
        new("site.documents", "Сайт", "Документи", All),
        new("site.gallery", "Сайт", "Галерея", All),
        new("site.page-seo", "Сайт", "SEO сторінок", ViewEdit),
        new("site.seo-settings", "Сайт", "Налаштування SEO сайту", ViewEdit),
        new("site.seo-review", "Сайт", "SEO-огляд", ViewOnly),
        new("site.redirects", "Сайт", "Переадресації", All),
        new("work.tasks", "Робота", "Мої задачі", All),
        new("reports.sales", "Звіти", "Аналіз продажів", ViewEdit),
        new("system.requisites", "Система", "Реквізити", ViewEdit),
        new("system.users", "Система", "Користувачі", ViewEdit),
        new("system.one-c-employees", "Система", "Співробітники 1С", ViewOnly),
        new("system.roles", "Система", "Ролі та доступ", All),
        new("system.work-report", "Система", "Звіт роботи", ViewEdit),
        new("system.background-tasks", "Система", "Фонові задачі", ViewEdit),
    ];

    public static IReadOnlyList<SpecialPermission> Specials { get; } =
    [
        new("extra.mobile-app", "Мобільний застосунок «Кедр Менеджер»"),
        new("extra.site-structure", "Структура каталогу на сайті"),
        new("extra.seo", "Редагування SEO"),
        new("extra.retail-prices", "Роздрібні ціни з Excel"),
        new("extra.purchase-prices", "Закупівельна ціна в картці товару"),
    ];

    /// <summary>Every code, in catalog order: each section's actions, then the special actions.</summary>
    public static IReadOnlyList<string> AllCodes { get; } =
        [.. Sections.SelectMany(section => section.Actions.Select(action => CodeOf(section.Code, action))),
         .. Specials.Select(special => special.Code)];

    /// <summary>
    /// Spec identity/004 R-1: every SEO change. Only the role «SEO-адмін» holds these; no other role can be given them.
    /// </summary>
    public static IReadOnlyList<string> SeoCodes { get; } =
    [
        CodeOf("site.page-seo", PermissionAction.Edit),
        CodeOf("site.seo-settings", PermissionAction.Edit),
        CodeOf("site.redirects", PermissionAction.Edit),
        CodeOf("site.redirects", PermissionAction.Delete),
        "extra.seo",
    ];

    /// <summary>The codes a role other than «SEO-адмін» can hold, in catalog order.</summary>
    public static IReadOnlyList<string> AssignableCodes { get; } = [.. AllCodes.Except(SeoCodes, StringComparer.Ordinal)];

    private static readonly HashSet<string> Known = new(AllCodes, StringComparer.Ordinal);

    private static readonly HashSet<string> Assignable = new(AssignableCodes, StringComparer.Ordinal);

    public static bool IsKnown(string code) => Known.Contains(code);

    public static bool IsAssignable(string code) => Assignable.Contains(code);

    public static PermissionSection? FindSection(string code) =>
        Sections.FirstOrDefault(section => section.Code == code);

    public static string CodeOf(string section, PermissionAction action) => $"{section}:{ActionName(action)}";

    public static string ActionName(PermissionAction action) => action switch
    {
        PermissionAction.View => "view",
        PermissionAction.Edit => "edit",
        PermissionAction.Delete => "delete",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown permission action."),
    };
}
