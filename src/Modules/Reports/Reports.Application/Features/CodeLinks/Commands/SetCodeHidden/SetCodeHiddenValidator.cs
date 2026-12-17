namespace Reports.Application.Features.CodeLinks.Commands.SetCodeHidden;

public sealed class SetCodeHiddenValidator : AbstractValidator<SetCodeHiddenCommand>
{
    public SetCodeHiddenValidator() =>
        RuleFor(x => x.Code).Must(code => StockCode.Create(code).IsSuccess)
            .WithMessage($"Код 1С — лише цифри, не більше {StockCode.MaxLength}.");
}
