namespace Reports.Domain.NameLinks;

public static class NameLinkErrors
{
    public static DomainError KindInvalid() =>
        new("Reports.NameLink.KindInvalid", "Невідомий вид зв'язку: потрібен товар або покупець.", Field: "kind");

    public static DomainError TargetCodeInvalid() =>
        new("Reports.NameLink.TargetCodeInvalid", "Код 1С для зв'язку порожній або задовгий.", Field: "targetCode");

    public static DomainError TargetNotFound(string code) =>
        DomainError.NotFound("Reports.NameLink.TargetNotFound", $"В адмінці немає запису з кодом {code}.");

    public static DomainError NameNotInReports() =>
        DomainError.NotFound("Reports.NameLink.NameNotInReports", "Такої назви немає в завантажених звітах.");

    public static DomainError OnlyBuyerNotInAdmin() =>
        new("Reports.NameLink.OnlyBuyerNotInAdmin", "Позначити «немає на сайті» можна лише покупця.", Field: "kind");
}
