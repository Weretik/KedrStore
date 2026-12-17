using System.Linq.Expressions;

namespace Reports.Application.Features.Uploads.Files;

/// <summary>The upload's file is there and is at most <see cref="MaxUploadBytes"/>; each upload command's validator adds these rules.</summary>
public static class ReportFileRules
{
    /// <summary>A month of the sales report is about 12 000 rows, under 1 MB as .xlsx; a year on twelve tabs stays far under 20 MB.</summary>
    public const long MaxUploadBytes = 20 * 1024 * 1024;

    /// <summary>The HTTP request limit: the file and the multipart overhead.</summary>
    public const long RequestLimit = MaxUploadBytes + 64 * 1024;

    public static void AddFileRules<T>(this AbstractValidator<T> validator, Expression<Func<T, ReportFileUpload?>> file)
    {
        var read = file.Compile();
        validator.RuleFor(file).NotNull().WithMessage("Виберіть файл звіту.").OverridePropertyName(UploadErrors.FileField);
        validator.RuleFor(x => read(x)!.Length)
            .Must(length => length is > 0 and <= MaxUploadBytes)
            .When(x => read(x) is not null)
            .WithMessage("Файл має бути Excel (.xlsx) розміром до 20 МБ.")
            .OverridePropertyName(UploadErrors.FileField);
    }
}
