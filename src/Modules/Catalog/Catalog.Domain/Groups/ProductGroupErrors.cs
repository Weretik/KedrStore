using BuildingBlocks.Domain.Abstractions.Errors;

namespace Catalog.Domain.Groups;

public static class ProductGroupErrors
{
    public static DomainError Required(string field) =>
        new($"Catalog.ProductGroup.{field}.Required", "Заповніть це поле.", Field: field);

    /// <summary>Spec identity/004 R-4: the search texts belong to the SEO administrator.</summary>
    public static DomainError SeoNotAllowed() =>
        DomainError.Forbidden("Catalog.ProductGroup.SeoNotAllowed", "Змінювати SEO може лише роль «SEO-адмін».");

    public static DomainError TooLong(string field, int maxLength, int length) =>
        new($"Catalog.ProductGroup.{field}.TooLong", $"Не більше {maxLength} символів (зараз {length}).", Field: field);

    public static DomainError TooManyDocuments(int max) =>
        new("Catalog.ProductGroup.Documents.TooMany", $"У моделі не більше {max} документів.", Field: "Documents");

    public static DomainError DocumentFileRepeated() =>
        new("Catalog.ProductGroup.Documents.FileRepeated", "Один файл не можна додати двічі.", Field: "Documents");

    public static DomainError DocumentNotFound() =>
        new("Catalog.ProductGroup.Documents.NotFound", "Документ уже видалено. Оновіть сторінку.", Field: "Documents");
}
