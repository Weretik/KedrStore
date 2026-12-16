namespace Reports.Domain.Names;

public static class ReportNameErrors
{
    public static DomainError Required() =>
        new("Reports.Name.Required", "Назва товару чи покупця порожня.", Field: "name");

    public static DomainError TooLong(int length) =>
        new("Reports.Name.TooLong", $"Назва довша за {ReportName.MaxLength} символів ({length}).", Field: "name");
}
