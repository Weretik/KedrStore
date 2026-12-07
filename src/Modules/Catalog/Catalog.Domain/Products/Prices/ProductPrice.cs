using BuildingBlocks.Domain.Monetary;
using Catalog.Domain.PriceTypes;

namespace Catalog.Domain.Products.Prices;

/// <summary>
/// The price of a product for one price type. Its currency is always the price type's (spec sales/010 R-01, R-02):
/// the 1C sync and the price file pass the type's currency, and a change of the type's currency re-stamps its prices.
/// </summary>
public class ProductPrice : BaseEntity<ProductPriceId>, IAggregateRoot
{
    #region Properties
    public string ProductTypeIdOneC { get; private set; } = null!;
    public ProductId ProductId { get; private set; }
    public PriceTypeId PriceTypeId { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyIso { get; private set; } = CurrencyCode.UahCode;
    public Money Price => Money.Create(Amount, CurrencyCode.FromStorage(CurrencyIso)).Value;

    /// <summary>
    /// When the owner's price file locked this price from the 1C sync (spec catalog/010); null while 1C owns it.
    /// </summary>
    public DateTimeOffset? LockedFromOneCAt { get; private set; }

    public bool IsLockedFromOneC => LockedFromOneCAt is not null;

    /// <summary>The 1C sync removes a price it no longer sends only while the price is not locked.</summary>
    public bool CanBeRemovedByOneC => !IsLockedFromOneC;
    #endregion

    public const decimal MaximumAmount = 5_000_000m;

    /// <summary>Prices in the owner's file are retail prices in hryvnias; the file takes only a hryvnia price type.</summary>
    public static readonly CurrencyCode FileCurrency = CurrencyCode.Uah;

    #region Constructors
    private ProductPrice() { }
    #endregion

    #region Factories
    public static DomainResult<ProductPrice> Create(string productTypeIdOneC, ProductId productId,
        PriceTypeId priceTypeId, Money price)
    {
        var created = new ProductPrice { ProductTypeIdOneC = productTypeIdOneC };
        var updated = created.Apply(productId, priceTypeId, price);
        return updated.IsFailure ? updated.Error! : created;
    }

    /// <summary>A retail price for a product that had none, from the owner's file (spec catalog/010 RP-03, RP-04).</summary>
    public static DomainResult<ProductPrice> CreateFromFile(string productTypeIdOneC, ProductId productId,
        PriceTypeId priceTypeId, decimal amount, bool lockFromOneC, DateTimeOffset now)
    {
        var created = Create(productTypeIdOneC, productId, priceTypeId, FileMoney(amount));
        if (created.IsFailure)
            return created.Error!;

        created.Value.LockedFromOneCAt = lockFromOneC ? now : null;
        return created;
    }

    /// <summary>
    /// The 1C sync's change (spec catalog/010 RP-05): a price locked by the owner's file keeps its amount.
    /// </summary>
    public DomainResult UpdateFromOneC(Money price)
        => IsLockedFromOneC ? ProductPriceErrors.LockedFromOneC() : Apply(ProductId, PriceTypeId, price);

    /// <summary>
    /// The price from the owner's file in hryvnias, rounded to kopiykas, locked from 1C or left to it
    /// (spec catalog/010 RP-03, RP-04). The value tells whether the amount changed.
    /// </summary>
    public DomainResult<bool> SetFromFile(decimal amount, bool lockFromOneC, DateTimeOffset now)
    {
        var money = FileMoney(amount);
        var changed = Amount != money.Amount || CurrencyIso != FileCurrency.Value;
        var applied = Apply(ProductId, PriceTypeId, money);
        if (applied.IsFailure)
            return applied.Error!;

        LockedFromOneCAt = lockFromOneC ? now : null;
        return changed;
    }

    /// <summary>Gives the price back to the 1C sync (spec catalog/010 RP-06); its amount stays until the next sync.</summary>
    public void UnlockFromOneC() => LockedFromOneCAt = null;

    private static Money FileMoney(decimal amount)
        => Money.Create(decimal.Round(amount, 2, MidpointRounding.AwayFromZero), FileCurrency).Value;

    private DomainResult Apply(ProductId productId, PriceTypeId priceTypeId, Money price)
    {
        var checks = new DomainChecks();
        if (productId.Value <= 0)
            checks.Check(ProductPriceErrors.ProductIdRequired());
        if (priceTypeId.Value <= 0)
            checks.Check(ProductPriceErrors.PriceTypeRequired());
        checks.Check(CheckMoney(price));
        if (checks.Error is { } error)
            return error;

        ProductId = productId;
        PriceTypeId = priceTypeId;
        Amount = price.Amount;
        CurrencyIso = price.Currency.Value;
        return DomainResult.Success();
    }
    #endregion

    #region Validation
    private static DomainResult CheckMoney(Money price)
    {
        if (!price.Currency.IsDefined)
            return MoneyErrors.CurrencyRequired();
        if (price.Amount < 0m)
            return ProductPriceErrors.AmountNegative();
        if (price.Amount > MaximumAmount)
            return ProductPriceErrors.AmountOutOfRange();
        return DomainResult.Success();
    }
    #endregion
}
