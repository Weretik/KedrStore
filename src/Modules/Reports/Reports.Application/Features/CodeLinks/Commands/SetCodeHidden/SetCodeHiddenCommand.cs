namespace Reports.Application.Features.CodeLinks.Commands.SetCodeHidden;

/// <summary>Spec reports/003 S-10: marks (<paramref name="Hidden"/>) or unmarks a movement code «Не потрібен».</summary>
public sealed record SetCodeHiddenCommand(string Code, bool Hidden) : ICommand<Result<CodeHiddenDto>>;

public sealed record CodeHiddenDto(string Code, bool Hidden);
