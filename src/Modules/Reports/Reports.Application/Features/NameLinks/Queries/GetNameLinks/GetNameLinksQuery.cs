namespace Reports.Application.Features.NameLinks.Queries.GetNameLinks;

/// <summary>R-8: product or buyer names of the stored reports with their links; by default only those without one.</summary>
public sealed record GetNameLinksQuery(
    NameLinkKind Kind,
    bool OnlyUnlinked = true,
    string? Search = null,
    int Page = 1,
    int PageSize = 50) : IQuery<Result<NameLinksPageDto>>;
