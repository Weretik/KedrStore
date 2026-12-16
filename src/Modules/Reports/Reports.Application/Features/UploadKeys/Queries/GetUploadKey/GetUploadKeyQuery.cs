namespace Reports.Application.Features.UploadKeys.Queries.GetUploadKey;

/// <summary>R-12: the active key's prefix and dates, never the key itself.</summary>
public sealed record GetUploadKeyQuery : IQuery<Result<UploadKeyDto>>;

/// <param name="Active">False when no key works now.</param>
public sealed record UploadKeyDto(bool Active, string? Prefix, DateTimeOffset? CreatedAt, DateTimeOffset? LastUsedAt);
