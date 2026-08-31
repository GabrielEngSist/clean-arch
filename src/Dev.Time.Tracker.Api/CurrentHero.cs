using Dev.Time.Tracker.Infrastructure.Auth;

namespace Dev.Time.Tracker.Api;

public static class CurrentHero
{
    public const string CookieName = "dtt.sid";

    public static Guid? ReadId(HttpContext http, SessionSigner signer)
    {
        if (http.Request.Cookies.TryGetValue(CookieName, out var cookie))
        {
            var ticket = signer.Read(cookie);
            if (ticket is not null)
            {
                return ticket.HeroId;
            }
        }

        if (Guid.TryParse(http.User?.FindFirst("hero_id")?.Value, out var fromClaim))
        {
            return fromClaim;
        }

        return null;
    }

    public static Guid Require(HttpContext http, SessionSigner signer) =>
        ReadId(http, signer) ?? throw new UnauthorizedAccessException("Sessão ausente. Entre como herói.");

    public static void WriteCookie(HttpResponse response, string token, bool secure)
    {
        response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = secure,
            Expires = DateTimeOffset.UtcNow.AddDays(14),
            Path = "/"
        });
    }
}
