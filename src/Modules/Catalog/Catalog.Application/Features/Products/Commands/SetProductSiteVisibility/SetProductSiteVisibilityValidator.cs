using Catalog.Contracts.Products.SiteVisibility;

namespace Catalog.Application.Features.Products.Commands.SetProductSiteVisibility;

/// <summary>SV-01: a positive product id and one of the three wire values.</summary>
public sealed class SetProductSiteVisibilityValidator : AbstractValidator<SetProductSiteVisibilityCommand>
{
    public SetProductSiteVisibilityValidator()
    {
        RuleFor(command => command.ProductId).GreaterThan(0);
        RuleFor(command => command.Request).NotNull();
        RuleFor(command => command.Request.SiteVisibility)
            .Must(value => SiteVisibilityValues.All.Contains(value))
            .WithMessage("Оберіть: як в 1С, так або ні.")
            .When(command => command.Request is not null)
            .OverridePropertyName("siteVisibility");
    }
}
