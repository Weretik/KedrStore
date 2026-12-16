namespace Reports.Application.Features.NameLinks.Commands.LinkName;

public sealed class LinkNameValidator : AbstractValidator<LinkNameCommand>
{
    public LinkNameValidator()
    {
        RuleFor(x => x.Kind).IsInEnum().WithMessage("Вид зв'язку — товар або покупець.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву зі звіту.")
            .MaximumLength(ReportName.MaxLength).WithMessage($"Назва — не більше {ReportName.MaxLength} символів.");
        RuleFor(x => x.TargetCode).NotEmpty().WithMessage("Виберіть товар або клієнта.")
            .MaximumLength(LinkTarget.CodeMaxLength).WithMessage("Задовгий код 1С.");
    }
}
