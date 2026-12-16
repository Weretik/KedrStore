namespace Reports.Application.Features.UploadKeys.Queries.GetUploadKey;

public sealed class GetUploadKeyHandler(IReadReportsDbContext db) : IQueryHandler<GetUploadKeyQuery, Result<UploadKeyDto>>
{
    public async ValueTask<Result<UploadKeyDto>> Handle(GetUploadKeyQuery query, CancellationToken cancellationToken)
    {
        var active = await db.UploadKeys.AsNoTracking()
            .Where(key => key.RevokedAt == null)
            .OrderByDescending(key => key.CreatedAt)
            .Select(key => new UploadKeyDto(true, key.Prefix, key.CreatedAt, key.LastUsedAt))
            .FirstOrDefaultAsync(cancellationToken);
        return Result.Success(active ?? new UploadKeyDto(false, null, null, null));
    }
}
