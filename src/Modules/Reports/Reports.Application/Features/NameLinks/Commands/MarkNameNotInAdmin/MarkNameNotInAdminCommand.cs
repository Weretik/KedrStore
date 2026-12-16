namespace Reports.Application.Features.NameLinks.Commands.MarkNameNotInAdmin;

/// <summary>
/// R-10: a person marks a buyer of the reports as missing from the Admin (1C does not send it to the site yet).
/// </summary>
public sealed record MarkNameNotInAdminCommand(string Name) : ICommand<Result<MarkNameNotInAdminResponse>>;

/// <param name="NameKey">The buyer's name key, as the name links list gives it.</param>
public sealed record MarkNameNotInAdminResponse(string NameKey);
