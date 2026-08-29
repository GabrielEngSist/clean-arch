namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface IShareStore
{
    Task<string> CreateAsync(string json, CancellationToken cancellationToken);
    Task<string?> GetAsync(string id, CancellationToken cancellationToken);
}
