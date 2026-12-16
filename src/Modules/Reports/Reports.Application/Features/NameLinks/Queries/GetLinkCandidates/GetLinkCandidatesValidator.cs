namespace Reports.Application.Features.NameLinks.Queries.GetLinkCandidates;

public sealed class GetLinkCandidatesValidator : AbstractValidator<GetLinkCandidatesQuery>
{
    public const int MaxLimit = 50;

    public GetLinkCandidatesValidator()
    {
        RuleFor(x => x.Kind).IsInEnum().WithMessage("Вид зв'язку — товар або покупець.");
        RuleFor(x => x.Search).NotEmpty().WithMessage("Введіть назву або код для пошуку.")
            .MaximumLength(200).WithMessage("Пошук — не більше 200 символів.");
        RuleFor(x => x.Limit).InclusiveBetween(1, MaxLimit).WithMessage($"Від 1 до {MaxLimit} варіантів.");
    }
}
