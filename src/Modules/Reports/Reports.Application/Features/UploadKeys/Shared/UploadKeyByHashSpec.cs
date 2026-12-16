namespace Reports.Application.Features.UploadKeys.Shared;

/// <summary>R-12: the key whose hash a request sent, if it is not revoked.</summary>
public sealed class UploadKeyByHashSpec : Specification<UploadKey>, ISingleResultSpecification<UploadKey>
{
    public UploadKeyByHashSpec(string hash) => Query.Where(key => key.Hash == hash && key.RevokedAt == null);
}
