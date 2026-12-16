namespace Reports.Domain.SalesUploads;

/// <summary>R-13: «в черзі» → «в обробці» → «готово» or «помилка».</summary>
public enum SalesUploadStatus
{
    Queued = 0,
    Processing = 1,
    Done = 2,
    Failed = 3,
}
