using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Dev.Time.Tracker.Infrastructure.Auth;

public sealed record SessionTicket(Guid HeroId, DateTimeOffset ExpiresAt);

public sealed class SessionSigner
{
    private readonly byte[] _key;

    public SessionSigner(string signingKey)
    {
        _key = SHA256.HashData(Encoding.UTF8.GetBytes(signingKey));
    }

    public string Issue(Guid heroId, TimeSpan lifetime)
    {
        var ticket = new SessionTicket(heroId, DateTimeOffset.UtcNow.Add(lifetime));
        var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ticket)));
        var sig = Convert.ToBase64String(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload)));
        return $"{payload}.{sig}";
    }

    public SessionTicket? Read(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var parts = token.Split('.', 2);
        if (parts.Length != 2)
        {
            return null;
        }

        var expected = Convert.ToBase64String(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(parts[0])));
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(parts[1])))
        {
            return null;
        }

        try
        {
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(parts[0]));
            var ticket = JsonSerializer.Deserialize<SessionTicket>(json);
            if (ticket is null || ticket.ExpiresAt < DateTimeOffset.UtcNow)
            {
                return null;
            }

            return ticket;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
