namespace Reports.Application.Features.CodeLinks.Commands.SetCodeLink;

public sealed class SetCodeLinkValidator : AbstractValidator<SetCodeLinkCommand>
{
    public SetCodeLinkValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Вкажіть назву товару з продажів.")
            .MaximumLength(ReportName.MaxLength).WithMessage($"Назва — не більше {ReportName.MaxLength} символів.");
        RuleFor(x => x.Code).Must(code => StockCode.Create(code!).IsSuccess)
            .When(x => !string.IsNullOrWhiteSpace(x.Code))
            .WithMessage($"Код 1С — лише цифри, не більше {StockCode.MaxLength}.");
        RuleFor(x => x.NotProduct).Equal(false).When(x => !string.IsNullOrWhiteSpace(x.Code))
            .WithMessage("Виберіть код або «Не товар», не обидва.");
    }
}
