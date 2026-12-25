namespace Catalog.Application.Features.SiteModelDocuments.Commands.UploadSiteModelDocumentFile;

public sealed class UploadSiteModelDocumentFileValidator : AbstractValidator<UploadSiteModelDocumentFileCommand>
{
    /// <summary>A scanned instruction with drawings fits; Cloud Run refuses requests over 32 MB.</summary>
    public const long MaxUploadBytes = 20 * 1024 * 1024;

    public UploadSiteModelDocumentFileValidator()
    {
        RuleFor(x => x.File).NotNull().WithMessage("Виберіть файл PDF.").OverridePropertyName("file");
        RuleFor(x => x.File.Length)
            .GreaterThan(0).WithMessage("Файл порожній.")
            .LessThanOrEqualTo(MaxUploadBytes).WithMessage("Файл має бути не більше 20 МБ.")
            .When(x => x.File is not null)
            .OverridePropertyName("file");
    }
}
