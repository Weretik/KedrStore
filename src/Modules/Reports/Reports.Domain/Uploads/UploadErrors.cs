namespace Reports.Domain.SalesUploads;

public static class SalesUploadErrors
{
    public const int FileNameMaxLength = 260;
    public const int ErrorMaxLength = 2000;

    /// <summary>A stopped job may leave an upload «в обробці»; after this many starts it is failed, not queued again.</summary>
    public const int MaxAttempts = 3;

    public static DomainError Empty() =>
        new("Reports.Upload.Empty", "Файл порожній.", Field: SalesMonths.SalesMonthErrors.FileField);

    public static DomainError FileNameTooLong(int length) =>
        new("Reports.Upload.FileNameTooLong", $"Назва файлу довша за {FileNameMaxLength} символів ({length}).",
            Field: SalesMonths.SalesMonthErrors.FileField);

    public static DomainError NotQueued() =>
        DomainError.Conflict("Reports.Upload.NotQueued", "Це завантаження вже не в черзі.");

    public static DomainError NotProcessing() =>
        DomainError.Conflict("Reports.Upload.NotProcessing", "Це завантаження зараз не обробляється.");

    public const string InterruptedTooOften =
        "Обробку перервано кілька разів. Завантажте файл ще раз або повідомте розробника.";
}
