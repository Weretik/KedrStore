namespace Catalog.Application.Features.Products.Commands.SetProductSiteVisibility;

/// <summary>One product that is not deleted, tracked.</summary>
internal sealed class ActiveProductByIdSpec : SingleResultSpecification<Product>
{
    public ActiveProductByIdSpec(ProductId id) => Query.Where(product => product.Id == id && !product.IsDeleted);
}
