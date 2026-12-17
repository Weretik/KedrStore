namespace Reports.Api.Endpoints;

/// <summary>Reads an enum query parameter of the Reports endpoints (`subject`, `group`, `class`, `measure`, …).</summary>
internal static class QueryEnum
{
    /// <summary>An empty value takes the default; an unknown one becomes 0, which the validator answers with 400.</summary>
    internal static TEnum Parse<TEnum>(string? text, TEnum fallback) where TEnum : struct, Enum =>
        string.IsNullOrWhiteSpace(text) ? fallback
        : Enum.TryParse<TEnum>(text, ignoreCase: true, out var value) && Enum.IsDefined(value) ? value
        : default;
}
