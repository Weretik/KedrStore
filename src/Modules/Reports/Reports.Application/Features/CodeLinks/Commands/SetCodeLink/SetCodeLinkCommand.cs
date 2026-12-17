namespace Reports.Application.Features.CodeLinks.Commands.SetCodeLink;

/// <summary>
/// Spec reports/003 S-9: a person links the sales product <paramref name="Name"/> with the 1C <paramref name="Code"/>,
/// marks it «Не товар» (<paramref name="NotProduct"/>), or with neither removes their decision.
/// </summary>
public sealed record SetCodeLinkCommand(string Name, string? Code, bool NotProduct)
    : ICommand<Result<CodeLinkStateDto>>;

/// <summary>The person's decision now: a code, «Не товар», or none (<paramref name="Code"/> null and not «Не товар»).</summary>
public sealed record CodeLinkStateDto(string Name, string NameKey, string? Code, bool NotProduct);
