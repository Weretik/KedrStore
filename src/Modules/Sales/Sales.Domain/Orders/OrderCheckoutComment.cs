using BuildingBlocks.Domain.Monetary;

namespace Sales.Domain.Orders;

/// <summary>
/// The marks a workspace checkout adds to the manager's comment for 1C (spec sales/010 R-05): the order's currency
/// label, and the number of the other order when the checkout was split by currency. 1C staff read them, since 1C takes
/// the order's currency from its first line.
/// </summary>
public static class OrderCheckoutComment
{
    public const string UahLabel = "Гривнева заявка";
    public const string UsdLabel = "Доларова заявка";
    public const string Separator = " · ";
    public const string PairPrefix = "пара: ";

    /// <summary>Room for « · Доларова заявка · пара: » and the longest order number.</summary>
    public const int ReservedLength = 64;

    /// <summary>The longest comment a manager may type; the marks always fit in <see cref="Order.CommentMaxLength"/>.</summary>
    public const int ManagerCommentMaxLength = Order.CommentMaxLength - ReservedLength;

    public static string Label(CurrencyCode currency) => currency == CurrencyCode.Usd ? UsdLabel : UahLabel;

    internal static string Compose(string? managerComment, CurrencyCode currency)
    {
        var comment = managerComment?.Trim();
        return string.IsNullOrEmpty(comment) ? Label(currency) : comment + Separator + Label(currency);
    }

    internal static string WithPair(string? comment, string pairOrderNumber)
        => (comment ?? string.Empty) + Separator + PairPrefix + pairOrderNumber.Trim();
}
