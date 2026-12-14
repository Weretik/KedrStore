using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Features.Groups.Shared;
using Catalog.Contracts.Products.SiteVisibility;
using Catalog.Domain.Products.Errors;

namespace Catalog.Application.Features.Products.Commands.SetProductSiteVisibility;

/// <summary>
/// Sets the choice through the product root (SV-04). When the result changes, the product list and the site models are
/// rebuilt in the same request, so the admin and the site follow at once (SV-05).
/// </summary>
public sealed class SetProductSiteVisibilityHandler(
    ICatalogRepository<Product> products,
    IProductListProjectionRebuilder projections,
    ProductGroupBuilder groups,
    TimeProvider clock)
    : ICommandHandler<SetProductSiteVisibilityCommand, Result<ProductSiteVisibilityDto>>
{
    public async ValueTask<Result<ProductSiteVisibilityDto>> Handle(SetProductSiteVisibilityCommand command,
        CancellationToken cancellationToken)
    {
        var product = await products.FirstOrDefaultAsync(
            new ActiveProductByIdSpec(ProductId.Create(command.ProductId)), cancellationToken);
        if (product is null)
            return Result.NotFound();

        var visibility = ProductSiteVisibilityNames.FromWire(command.Request.SiteVisibility);
        if (visibility is null)
            return ProductErrors.SiteVisibilityUnknown().ToResult<ProductSiteVisibilityDto>();

        var wasOnSite = product.ExportToSite;
        var changed = product.SetSiteVisibility(visibility.Value, clock.GetUtcNow());
        if (changed.IsFailure)
            return changed.Error!.ToResult<ProductSiteVisibilityDto>();

        if (changed.Value)
        {
            await products.SaveChangesAsync(cancellationToken);
            if (product.ExportToSite != wasOnSite)
            {
                await projections.RebuildAsync(cancellationToken);
                await groups.RunAsync(apply: true, cancellationToken);
            }
        }

        return Result.Success(new ProductSiteVisibilityDto(product.Id.Value, product.ExportToSite,
            product.ExportToSiteOneC, ProductSiteVisibilityNames.ToWire(product.SiteVisibility)));
    }
}
