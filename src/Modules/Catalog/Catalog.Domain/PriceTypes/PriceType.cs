using BuildingBlocks.Domain.Monetary;

namespace Catalog.Domain.PriceTypes;

/// <summary>
/// A 1C price type. 1C sends its name and the prices, never a currency: the currency is ours, set by staff
/// (spec sales/010 R-01, ADR-0018), and every price of the type is in it.
/// </summary>
public class PriceType : BaseEntity<PriceTypeId>, IAggregateRoot
{
    public string PriceTypeName { get; private set; } = null!;

    public CurrencyCode Currency { get; private set; } = CurrencyCode.Uah;

    private PriceType() { }
    private PriceType(PriceTypeId id, string priceTypeName, CurrencyCode currency)
    {
        Id = id;
        PriceTypeName = priceTypeName.Trim();
        Currency = currency;
    }

    /// <summary>A price type 1C sent for the first time: in dollars when its name has «$», otherwise in hryvnias (R-01).</summary>
    public static PriceType Create(PriceTypeId id, string priceTypeName)
        => new(id, priceTypeName, GuessCurrency(priceTypeName));

    /// <summary>The 1C sync changes only the name; the currency stays as staff set it (R-01).</summary>
    public void UpdateName(string priceTypeName)
        => PriceTypeName = priceTypeName.Trim();

    /// <summary>
    /// Staff set the currency (R-02). The site's retail type stays in hryvnias, because the site shows its prices as
    /// hryvnias. The value tells whether the currency changed.
    /// </summary>
    public DomainResult<bool> ChangeCurrency(CurrencyCode currency, bool isSiteRetailType)
    {
        if (!currency.IsDefined)
            return MoneyErrors.CurrencyRequired();
        if (currency == Currency)
            return false;
        if (isSiteRetailType && currency != CurrencyCode.Uah)
            return PriceTypeErrors.RetailMustBeUah(PriceTypeName);

        Currency = currency;
        return true;
    }

    private static CurrencyCode GuessCurrency(string priceTypeName)
        => priceTypeName.Contains('$', StringComparison.Ordinal) ? CurrencyCode.Usd : CurrencyCode.Uah;
}
