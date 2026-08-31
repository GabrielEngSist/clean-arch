using System.Security.Cryptography;
using System.Text;

namespace Dev.Time.Tracker.Application.Integrations;

public static class ApiKeyFactory
{
    public const string Prefix = "dtrk_";

    public static (string Plaintext, string Prefix, string Hash) Issue()
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var plaintext = Prefix + token;
        var prefix = plaintext[..Math.Min(12, plaintext.Length)];
        return (plaintext, prefix, Hash(plaintext));
    }

    public static string Hash(string plaintext) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plaintext))).ToLowerInvariant();

    public static string PrefixOf(string presented)
    {
        var value = presented.Trim();
        return value.Length <= 12 ? value : value[..12];
    }

    public static bool MatchesHash(string plaintext, string hash)
    {
        var computed = Hash(plaintext);
        if (computed.Length != hash.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed),
            Encoding.UTF8.GetBytes(hash.ToLowerInvariant()));
    }
}
