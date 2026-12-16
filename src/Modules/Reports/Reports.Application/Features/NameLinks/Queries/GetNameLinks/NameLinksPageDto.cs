namespace Reports.Application.Features.NameLinks.Queries.GetNameLinks;

public sealed record NameLinksPageDto(IReadOnlyList<NameLinkRowDto> Items, int Page, int PageSize, int Total);

/// <param name="Lines">How many report lines carry this name, over all months.</param>
/// <param name="TargetCode">The linked Admin record's 1C code, or null without a link or with a mark.</param>
/// <param name="IsManual">True when a person chose the link or the mark.</param>
/// <param name="NotInAdmin">R-10: a buyer marked as missing from the Admin because 1C does not send it.</param>
public sealed record NameLinkRowDto(
    string Key,
    string Name,
    int Lines,
    string? TargetCode,
    string? TargetName,
    bool IsManual,
    bool NotInAdmin);
