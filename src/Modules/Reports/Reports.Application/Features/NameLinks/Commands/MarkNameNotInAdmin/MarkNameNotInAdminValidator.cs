namespace Reports.Application.Features.NameLinks.Commands.MarkNameNotInAdmin;

public sealed class MarkNameNotInAdminValidator : AbstractValidator<MarkNameNotInAdminCommand>
{
    public MarkNameNotInAdminValidator() =>
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву покупця зі звіту.")
            .MaximumLength(ReportName.MaxLength).WithMessage($"Назва — не більше {ReportName.MaxLength} символів.");
}
