using BuildingBlocks.Domain.Abstractions.Errors;

namespace Identity.Domain.Roles;

public static class StaffRoleErrors
{
    public static DomainError TitleTooShort() =>
        new("Identity.StaffRole.TitleTooShort", $"Назва ролі має містити щонайменше {RoleTitle.MinLength} символи.",
            Field: "title");

    public static DomainError TitleTooLong() =>
        new("Identity.StaffRole.TitleTooLong", $"Назва ролі не може бути довшою за {RoleTitle.MaxLength} символів.",
            Field: "title");

    public static DomainError DescriptionTooLong() =>
        new("Identity.StaffRole.DescriptionTooLong",
            $"Опис ролі не може бути довшим за {StaffRole.DescriptionMaxLength} символів.", Field: "description");

    public static DomainError UnknownPermission(string code) =>
        new("Identity.StaffRole.UnknownPermission", $"Невідоме право «{code}».", Field: "permissions");

    public static DomainError SeoReserved() =>
        new("Identity.StaffRole.SeoReserved", "Змінювати SEO може лише роль «SEO-адмін».", Field: "permissions");

    public static DomainError Locked() =>
        DomainError.Forbidden("Identity.StaffRole.Locked", "Цю роль не можна змінити чи видалити.");

    public static DomainError NotFound() =>
        DomainError.NotFound("Identity.StaffRole.NotFound", "Такої ролі немає.");

    public static DomainError TitleTaken() =>
        DomainError.Conflict("Identity.StaffRole.TitleTaken", "Роль з такою назвою вже є.");

    public static DomainError ReplacementRequired(int users) =>
        new("Identity.StaffRole.ReplacementRequired",
            $"Цю роль мають користувачі ({users}). Оберіть роль, яку вони отримають замість неї.",
            Field: "replacementRoleId");

    public static DomainError ReplacementInvalid() =>
        new("Identity.StaffRole.ReplacementInvalid", "Оберіть іншу наявну роль для цих користувачів.",
            Field: "replacementRoleId");
}
