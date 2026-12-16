namespace Reports.Application.Features.NameLinks.Commands.LinkName;

/// <summary>R-8: a person links a report name with the Admin product or client that has <paramref name="TargetCode"/>.</summary>
public sealed record LinkNameCommand(NameLinkKind Kind, string Name, string TargetCode)
    : ICommand<Result<LinkNameResponse>>;

/// <param name="Kind">«product» or «buyer».</param>
public sealed record LinkNameResponse(string Kind, string NameKey, string TargetCode, string TargetName);
