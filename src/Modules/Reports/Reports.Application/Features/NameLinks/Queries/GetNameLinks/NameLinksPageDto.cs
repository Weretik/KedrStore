namespace Reports.Application.Features.NameLinks.Queries.GetNameLinks;

public sealed record NameLinksPageDto(IReadOnlyList<NameLinkRowDto> Items, int Page, int PageSize, int Total);

/// <param name="Lines">How many report lines carry this name, over all months.</param>
/// <param name="TargetCode">The linked Admin record's 1C code, or null without a link.</param>
/// <param name="IsManual">True when a person chose the link.</param>
public sealed record NameLinkRowDto(
    string Key,
    string Name,
    int Lines,
    string? TargetCode,
    string? TargetName,
    bool IsManual);
