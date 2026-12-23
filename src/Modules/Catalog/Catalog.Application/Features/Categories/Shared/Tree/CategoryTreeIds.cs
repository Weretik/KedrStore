namespace Catalog.Application.Features.Categories.Shared.Tree;

/// <summary>IDs of selected categories and all their descendants among the given categories.</summary>
internal static class CategoryTreeIds
{
    /// <summary>One selected category; empty when it is not among the given categories.</summary>
    public static async Task<ProductCategoryId[]> ForSelectedTreeAsync(
        IQueryable<ProductCategory> categoriesQuery,
        int selectedCategoryId,
        CancellationToken cancellationToken)
        => await ForSelectedTreesAsync(categoriesQuery, [selectedCategoryId], cancellationToken) ?? [];

    /// <summary>Several selected categories, each ID once; null when any of them is not among the given categories.</summary>
    public static async Task<ProductCategoryId[]?> ForSelectedTreesAsync(
        IQueryable<ProductCategory> categoriesQuery,
        IReadOnlyCollection<int> selectedCategoryIds,
        CancellationToken cancellationToken)
    {
        var categories = await categoriesQuery
            .Select(category => new { category.Id, category.ParentId })
            .ToListAsync(cancellationToken);
        var known = categories.Select(category => category.Id).ToHashSet();
        var selectedIds = selectedCategoryIds.Select(ProductCategoryId.Create).ToArray();
        if (!selectedIds.All(known.Contains)) return null;

        var childrenByParent = categories
            .Where(category => category.ParentId.HasValue)
            .ToLookup(category => category.ParentId!.Value, category => category.Id);
        var result = new HashSet<ProductCategoryId>();
        var pending = new Stack<ProductCategoryId>(selectedIds);
        while (pending.TryPop(out var currentId))
        {
            if (!result.Add(currentId)) continue;
            foreach (var childId in childrenByParent[currentId]) pending.Push(childId);
        }

        return [.. result];
    }
}
