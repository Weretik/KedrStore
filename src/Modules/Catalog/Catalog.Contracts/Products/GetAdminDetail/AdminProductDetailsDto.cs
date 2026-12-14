namespace Catalog.Contracts.Products.GetAdminDetail;

public sealed record AdminProductDetailsDto
{
    public int Id { get; init; }
    public string NameUk { get; init; } = null!;
    public string NameRu { get; init; } = null!;
    public string ProductSlug { get; init; } = null!;
    public string Photo { get; init; } = null!;
    public string Scheme { get; init; } = null!;
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = null!;
    public bool InStock { get; init; }
    public bool IsSale { get; init; }
    public bool IsNew { get; init; }
    /// <summary>Shown on the site: the admin's choice, else the 1C flag (spec catalog/014).</summary>
    public bool ExportToSite { get; init; }
    /// <summary>The flag as 1C sent it.</summary>
    public bool ExportToSiteOneC { get; init; }
    /// <summary>The admin's choice: <c>asOneC</c>, <c>shown</c> or <c>hidden</c>.</summary>
    public string SiteVisibility { get; init; } = null!;
    public decimal? Price { get; init; }
    public decimal Stock { get; init; }
    public int QuantityInPack { get; init; }
}
