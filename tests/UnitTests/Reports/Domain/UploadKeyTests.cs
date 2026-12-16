using Reports.Domain.UploadKeys;

namespace UnitTests.Reports.Domain;

/// <summary>Spec reports/001 R-12.</summary>
public sealed class UploadKeyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Key_StoresOnlyItsHashAndPrefix()
    {
        var secret = UploadKeySecret.New();
        var key = UploadKey.Create(secret, Now).Value;

        Assert.StartsWith(UploadKeySecret.Start, secret.Key);
        Assert.True(secret.Key.Length > 40);
        Assert.Equal(secret.Key[..UploadKeySecret.PrefixLength], key.Prefix);
        Assert.Equal(UploadKeySecret.HashOf(secret.Key), key.Hash);
        Assert.Equal(UploadKeySecret.HashLength, key.Hash.Length);
        Assert.DoesNotContain(secret.Key, key.Hash);
        Assert.NotEqual(secret.Key, UploadKeySecret.New().Key);
    }

    [Fact]
    public void Revoke_IsFinal_AndARepeatChangesNothing()
    {
        var key = UploadKey.Create(UploadKeySecret.New(), Now).Value;

        key.Revoke(Now);
        key.Revoke(Now.AddDays(1));

        Assert.False(key.IsActive);
        Assert.Equal(Now, key.RevokedAt);
    }
}
