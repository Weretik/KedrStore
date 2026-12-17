using Catalog.Application.Abstractions.Persistence;
using Catalog.Domain.Groups;

namespace Catalog.Application.Features.Categories.Shared.Stats;

/// <summary>Reads the list projection, which already excludes deleted products and products of deleted categories.</summary>
public sealed class CategoryStatsReader(IReadCatalogDbContext catalogDbContext) : ICategoryStatsReader
{
    /// <summary>
    /// A product of an accepted model is counted in its model's category, any other in its own 1C category (spec
    /// catalog/007 R-24), the same placement the public model catalog uses.
    /// </summary>
    public async Task<IReadOnlyDictionary<int, CategoryStats>> LoadDirectAsync(CancellationToken cancellationToken)
    {
        var products = await catalogDbContext.ProductListProjections.AsNoTracking()
            .Where(projection => projection.ExportToSite)
            .Select(projection => new { projection.ProductId, projection.CategoryId, projection.RetailPrice })
            .ToListAsync(cancellationToken);

        var accepted = await catalogDbContext.ProductGroups.AsNoTracking()
            .Where(model => model.Status == ProductGroupStatus.Accepted)
            .Select(model => new { model.Id, model.CategoryId })
            .ToListAsync(cancellationToken);
        var modelCategory = accepted.ToDictionary(model => model.Id, model => model.CategoryId);
        var acceptedIds = modelCategory.Keys.ToList();
        var members = await catalogDbContext.ProductGroupMembers.AsNoTracking()
            .Where(member => member.GroupId != null && acceptedIds.Contains(member.GroupId.Value))
            .Select(member => new { member.ProductId, GroupId = member.GroupId!.Value })
            .ToListAsync(cancellationToken);
        var placedByModel = new Dictionary<ProductId, ProductCategoryId>();
        foreach (var member in members)
            placedByModel.TryAdd(member.ProductId, modelCategory[member.GroupId]);

        return products
            .GroupBy(product => placedByModel.GetValueOrDefault(product.ProductId, product.CategoryId))
            .ToDictionary(group => group.Key.Value, group => new CategoryStats(
                group.Count(), group.Min(product => product.RetailPrice), group.Max(product => product.RetailPrice)));
    }

    public async Task<IReadOnlyDictionary<int, DateTimeOffset>> LoadContentChangesAsync(string language,
        CancellationToken cancellationToken)
        => await catalogDbContext.CategoryContents.AsNoTracking()
            .Where(content => content.Language == language)
            .Select(content => new { content.CategoryId, content.UpdatedAt })
            .ToDictionaryAsync(content => content.CategoryId.Value, content => content.UpdatedAt, cancellationToken);
}
