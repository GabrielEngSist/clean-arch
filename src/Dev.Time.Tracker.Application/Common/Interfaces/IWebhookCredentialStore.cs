namespace Dev.Time.Tracker.Application.Common.Interfaces;

public sealed class WebhookCredential
{
    public Guid Id { get; init; }
    public required string Source { get; init; }
    public required string Secret { get; init; }
    public Guid? ServerId { get; init; }
}

public interface IWebhookCredentialStore
{
    Task<WebhookCredential?> GetBySourceAsync(string source, CancellationToken cancellationToken);
    Task SaveAsync(WebhookCredential credential, CancellationToken cancellationToken);
}
