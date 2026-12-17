using System.Globalization;

namespace Reports.Api.Endpoints;

/// <summary>Reads the `month` query parameter of the stock endpoints (spec reports/003 S-23).</summary>
internal static class StockMonthParameter
{
    /// <summary>
    /// `YYYY-MM` or a full date of that month; empty takes the default month. Any other text becomes
    /// <see cref="DateOnly.MinValue"/>, which the validator answers with 400.
    /// </summary>
    internal static DateOnly? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var value = text.Trim();
        return DateOnly.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            ? month
            : DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
                ? day
                : DateOnly.MinValue;
    }
}
