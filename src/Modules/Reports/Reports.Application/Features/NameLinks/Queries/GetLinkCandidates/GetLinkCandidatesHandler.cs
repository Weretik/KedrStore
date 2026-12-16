using Reports.Application.Features.NameLinks.Shared;

namespace Reports.Application.Features.NameLinks.Queries.GetLinkCandidates;

public sealed class GetLinkCandidatesHandler(NameDirectories directories)
    : IQueryHandler<GetLinkCandidatesQuery, Result<IReadOnlyList<LinkCandidateDto>>>
{
    public async ValueTask<Result<IReadOnlyList<LinkCandidateDto>>> Handle(GetLinkCandidatesQuery query,
        CancellationToken cancellationToken)
    {
        var entries = await directories.For(query.Kind).SearchAsync(query.Search.Trim(), query.Limit,
            cancellationToken);
        return Result.Success<IReadOnlyList<LinkCandidateDto>>(
            entries.Select(entry => new LinkCandidateDto(entry.Code, entry.Name)).ToList());
    }
}
