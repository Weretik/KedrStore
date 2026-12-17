namespace Reports.Domain.Uploads;

/// <summary>A queued report upload (reports/001 R-13, reports/003 S-2): «в черзі» → «в обробці» → «готово» or «помилка».</summary>
public enum UploadStatus
{
    Queued = 0,
    Processing = 1,
    Done = 2,
    Failed = 3,
}
