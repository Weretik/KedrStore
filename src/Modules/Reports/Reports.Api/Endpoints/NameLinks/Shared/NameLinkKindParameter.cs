using Reports.Domain.NameLinks;

namespace Reports.Api.Endpoints.NameLinks.Shared;

/// <summary>«product» or «buyer» from the request; anything else is 0, which the validators refuse.</summary>
internal static class NameLinkKindParameter
{
    public static NameLinkKind Parse(string? text) =>
        Enum.TryParse<NameLinkKind>(text, ignoreCase: true, out var kind) && Enum.IsDefined(kind) ? kind : default;
}
