using Catalog.Contracts.SiteModels;
using Catalog.Domain.Groups.Documents;

namespace Catalog.Application.Features.SiteModelDocuments.Commands.SetSiteModelDocuments;

public sealed class SetSiteModelDocumentsValidator : AbstractValidator<SetSiteModelDocumentsCommand>
{
    public SetSiteModelDocumentsValidator()
    {
        RuleFor(command => command.ModelId).GreaterThan(0);
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Items).NotNull()
                .Must(items => items is null || items.Count <= ProductGroupDocumentList.MaxDocuments)
                .WithMessage($"У моделі не більше {ProductGroupDocumentList.MaxDocuments} документів.")
                .OverridePropertyName("items");
            RuleForEach(command => command.Request.Items).NotNull().SetValidator(new ItemValidator())
                .OverridePropertyName("items");
        });
    }

    private sealed class ItemValidator : AbstractValidator<SetSiteModelDocumentItem>
    {
        public ItemValidator()
        {
            RuleFor(item => item.Id).GreaterThan(0).When(item => item.Id is not null).OverridePropertyName("id");
            RuleFor(item => item.FileId).GreaterThan(0).WithMessage("Додайте файл.").OverridePropertyName("fileId");
            RuleFor(item => item.TitleUk).NotEmpty().WithMessage("Напишіть назву українською.")
                .MaximumLength(ProductGroupDocumentTitle.MaxLength).OverridePropertyName("titleUk");
            RuleFor(item => item.TitleRu).MaximumLength(ProductGroupDocumentTitle.MaxLength)
                .OverridePropertyName("titleRu");
        }
    }
}
