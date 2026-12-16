namespace Reports.Application.Features.NameLinks.Queries.GetLinkCandidates;

/// <summary>R-8: Admin products or clients whose code or name has every word of <paramref name="Search"/>.</summary>
public sealed record GetLinkCandidatesQuery(NameLinkKind Kind, string Search, int Limit = 20)
    : IQuery<Result<IReadOnlyList<LinkCandidateDto>>>;

/// <summary>An Admin product or client a name can be linked with: its 1C code and name.</summary>
public sealed record LinkCandidateDto(string Code, string Name);
