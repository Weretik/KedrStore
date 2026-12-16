namespace Reports.Application.Features.SalesUploads.Commands.QueueSalesUpload;

public sealed class QueueSalesUploadValidator : AbstractValidator<QueueSalesUploadCommand>
{
    /// <summary>A month of the report is about 12 000 rows, under 1 MB as .xlsx; a year on twelve tabs stays far under 20 MB.</summary>
    public const long MaxUploadBytes = 20 * 1024 * 1024;

    public QueueSalesUploadValidator()
    {
        RuleFor(x => x.File).NotNull().WithMessage("Виберіть файл звіту.").OverridePropertyName("file");
        RuleFor(x => x.File.Length)
            .Must(length => length is > 0 and <= MaxUploadBytes)
            .When(x => x.File is not null)
            .WithMessage("Файл має бути Excel (.xlsx) розміром до 20 МБ.")
            .OverridePropertyName("file");
        RuleFor(x => x.Source).IsInEnum();
    }
}
