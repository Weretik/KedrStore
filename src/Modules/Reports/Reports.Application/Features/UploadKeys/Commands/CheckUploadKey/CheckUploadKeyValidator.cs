namespace Reports.Application.Features.UploadKeys.Commands.CheckUploadKey;

/// <summary>Only the size: a missing or wrong key is the handler's 401, not a 400 that tells keys apart.</summary>
public sealed class CheckUploadKeyValidator : AbstractValidator<CheckUploadKeyCommand>
{
    public const int MaxKeyLength = 200;

    public CheckUploadKeyValidator() =>
        RuleFor(x => x.Key).MaximumLength(MaxKeyLength).WithMessage("Ключ задовгий.");
}
