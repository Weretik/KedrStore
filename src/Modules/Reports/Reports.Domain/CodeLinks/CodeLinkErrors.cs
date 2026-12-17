namespace Reports.Domain.CodeLinks;

public static class CodeLinkErrors
{
    public static DomainError CodeNotInMovement(string code) =>
        DomainError.NotFound("Reports.CodeLink.CodeNotInMovement", $"Коду {code} немає в завантаженому русі товарів.");

    public static DomainError NameNotInSales() =>
        DomainError.NotFound("Reports.CodeLink.NameNotInSales", "Такої назви немає в завантажених продажах.");

    public static DomainError LinkedMeanwhile() =>
        DomainError.Conflict("Reports.CodeLink.LinkedMeanwhile", "Цю назву щойно зіставлено. Оновіть сторінку.");

    public static DomainError HiddenMeanwhile() =>
        DomainError.Conflict("Reports.CodeLink.HiddenMeanwhile", "Цей код щойно позначено. Оновіть сторінку.");
}
