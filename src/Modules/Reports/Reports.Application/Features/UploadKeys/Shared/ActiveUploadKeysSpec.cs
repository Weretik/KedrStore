namespace Reports.Application.Features.UploadKeys.Shared;

/// <summary>R-12: the keys not revoked yet (at most one in normal work).</summary>
public sealed class ActiveUploadKeysSpec : Specification<UploadKey>
{
    public ActiveUploadKeysSpec() => Query.Where(key => key.RevokedAt == null);
}
