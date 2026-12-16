namespace Reports.Domain.SalesMonths;

public static class SalesMonthErrors
{
    public const string FileField = "file";

    public static DomainError PeriodReversed() =>
        new("Reports.Period.Reversed", "Дата «по» у звіті раніше за дату «з».", Field: FileField);

    public static DomainError PeriodSpansMonths() =>
        new("Reports.Period.SpansMonths",
            "Звіт має бути за один місяць: дати «з» і «по» в різних місяцях.", Field: FileField);

    public static DomainError LinesRequired() =>
        new("Reports.Lines.Required", "У звіті немає жодного рядка товару.", Field: FileField);

    public static DomainError SourceNameTooLong(int length) =>
        new("Reports.Source.TooLong", $"Назва файлу довша за {SalesMonth.SourceNameMaxLength} символів ({length}).",
            Field: FileField);
}
