using System.Security.Cryptography;
using System.Text;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Application.Ingestion;
using Dev.Time.Tracker.Application.Integrations;
using Dev.Time.Tracker.Domain.World;

namespace Dev.Time.Tracker.Infrastructure.Auth;

public sealed class HmacWebhookAuthenticator : IWebhookAuthenticator
{
    private readonly IIntegrationStore _integrations;

    public HmacWebhookAuthenticator(IIntegrationStore integrations) => _integrations = integrations;

    public async Task<Integration?> AuthenticateAsync(
        Guid integrationId,
        string? authorizationHeader,
        string? signatureHeader,
        string rawBody,
        CancellationToken cancellationToken)
    {
        var integration = await _integrations.GetByIdAsync(integrationId, cancellationToken);
        if (integration is null || integration.RevokedAt is not null)
        {
            return null;
        }

        var bearerOk = MatchesBearer(StripBearer(authorizationHeader), integration);
        var hmacOk = !string.IsNullOrWhiteSpace(signatureHeader) &&
                     HmacMatches(integration.Secret, signatureHeader, rawBody);
        return bearerOk || hmacOk ? integration : null;
    }

    public async Task<Integration?> AuthenticateBearerAsync(string? authorizationHeader, CancellationToken cancellationToken)
    {
        var token = StripBearer(authorizationHeader);
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var matches = await _integrations.ListByPrefixAsync(ApiKeyFactory.PrefixOf(token), cancellationToken);
        return matches.FirstOrDefault(item =>
            item.RevokedAt is null && ApiKeyFactory.MatchesHash(token, item.KeyHash));
    }

    public static string? StripBearer(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? trimmed["Bearer ".Length..].Trim()
            : trimmed;
    }

    public static bool HmacMatches(string secret, string signatureHeader, string rawBody)
    {
        var provided = signatureHeader.Trim();
        if (provided.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
        {
            provided = provided["sha256=".Length..];
        }

        var expected = Convert.ToHexString(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();
        if (provided.Length != expected.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(provided.ToLowerInvariant()),
            Encoding.UTF8.GetBytes(expected));
    }

    private static bool MatchesBearer(string? token, Integration integration) =>
        !string.IsNullOrWhiteSpace(token) && ApiKeyFactory.MatchesHash(token, integration.KeyHash);
}
