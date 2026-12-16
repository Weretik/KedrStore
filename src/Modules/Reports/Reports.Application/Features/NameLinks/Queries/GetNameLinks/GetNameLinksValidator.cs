namespace Reports.Application.Features.NameLinks.Queries.GetNameLinks;

public sealed class GetNameLinksValidator : AbstractValidator<GetNameLinksQuery>
{
    public const int MaxPageSize = 100;

    public GetNameLinksValidator()
    {
        RuleFor(x => x.Kind).IsInEnum().WithMessage("Вид зв'язку — товар або покупець.");
        RuleFor(x => x.Search).MaximumLength(200).WithMessage("Пошук — не більше 200 символів.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Сторінка починається з 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize)
            .WithMessage($"На сторінці від 1 до {MaxPageSize} назв.");
    }
}
