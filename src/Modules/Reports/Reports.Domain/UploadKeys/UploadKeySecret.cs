using System.Security.Cryptography;
using System.Text;

namespace Reports.Domain.UploadKeys;

/// <summary>
/// R-12: the key a script sends to upload sales reports. Only its SHA-256 hash and a short prefix are stored; the
/// key itself is shown once, when it is made.
/// </summary>
public readonly record struct UploadKeySecret
{
    public const string Start = "kedr_rep_";
    public const int PrefixLength = 13;
    public const int HashLength = 64;

    private UploadKeySecret(string key) => Key = key;

    public string Key { get; }

    /// <summary>«kedr_rep_AbCd»: enough to recognise the key in the admin, useless to guess it.</summary>
    public string Prefix => Key[..PrefixLength];

    public string Hash => HashOf(Key);

    /// <summary>A new random key: 32 bytes in URL-safe base64.</summary>
    public static UploadKeySecret New() =>
        new(Start + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_'));

    /// <summary>Lower-case hex SHA-256 of what a request sent, to look the key up without storing it.</summary>
    public static string HashOf(string key) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key.Trim())));
}
