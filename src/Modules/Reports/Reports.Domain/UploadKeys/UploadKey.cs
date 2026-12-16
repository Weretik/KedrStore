namespace Reports.Domain.UploadKeys;

/// <summary>
/// R-12: a key that lets a script on the owner's computer upload the sales report without signing in. It can do
/// nothing else. A new key revokes the earlier one; a revoked key never works again.
/// </summary>
public sealed class UploadKey : BaseAuditableEntity<UploadKeyId>, IAggregateRoot
{
    private UploadKey() { }

    public string Prefix { get; private set; } = null!;
    public string Hash { get; private set; } = null!;
    public DateTimeOffset? LastUsedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive => RevokedAt is null;

    public static DomainResult<UploadKey> Create(UploadKeySecret secret, DateTimeOffset now)
    {
        var key = new UploadKey { Prefix = secret.Prefix, Hash = secret.Hash };
        key.MarkAsCreated(now);
        return key;
    }

    /// <summary>A repeat changes nothing.</summary>
    public void Revoke(DateTimeOffset now)
    {
        if (RevokedAt is not null)
            return;
        RevokedAt = now;
        MarkAsUpdated(now);
    }

    public void MarkUsed(DateTimeOffset now) => LastUsedAt = now;
}
