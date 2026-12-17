using Reports.Domain.Uploads;

namespace Reports.Domain.StockMonths;

public static class StockMonthErrors
{
    public static DomainError CodeInvalid(string text) =>
        new("Reports.Stock.CodeInvalid", $"Код товару «{text}» має складатися лише з цифр (до {StockCode.MaxLength}).",
            Field: "code");

    public static DomainError RowsRequired() =>
        new("Reports.Stock.RowsRequired", "У звіті руху товарів немає жодного рядка товару.", Field: UploadErrors.FileField);

    public static DomainError SourceNameTooLong(int length) =>
        new("Reports.Stock.SourceTooLong", $"Назва файлу довша за {StockMonth.SourceNameMaxLength} символів ({length}).",
            Field: UploadErrors.FileField);

    public static DomainError OtherMonth() =>
        new("Reports.Stock.OtherMonth", "Новий звіт за інший місяць не може замінити цей місяць.",
            Field: UploadErrors.FileField);
}
