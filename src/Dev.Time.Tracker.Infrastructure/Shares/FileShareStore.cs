using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;

using Dev.Time.Tracker.Application.Common.Interfaces;

using Microsoft.Extensions.Hosting;

namespace Dev.Time.Tracker.Infrastructure.Shares;

public sealed class FileShareStore : IShareStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly ConcurrentDictionary<string, string> _items = new(StringComparer.Ordinal);
    private readonly Lock _fileLock = new();

    public FileShareStore(IHostEnvironment environment)
    {
        var directory = Path.Combine(environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(directory);
        _filePath = Path.Combine(directory, "shares.json");
        Load();
    }

    public Task<string> CreateAsync(string json, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
        var normalized = document.RootElement.GetRawText();

        var existing = _items.FirstOrDefault(pair => pair.Value == normalized);
        if (!string.IsNullOrEmpty(existing.Key))
        {
            return Task.FromResult(existing.Key);
        }

        string id;
        do
        {
            id = CreateId();
        }
        while (!_items.TryAdd(id, normalized));

        Persist();
        return Task.FromResult(id);
    }

    public Task<string?> GetAsync(string id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_items.TryGetValue(id, out var json) ? json : null);
    }

    private void Load()
    {
        if (!File.Exists(_filePath))
        {
            return;
        }

        var json = File.ReadAllText(_filePath);
        var items = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        if (items is null)
        {
            return;
        }

        foreach (var (id, payload) in items)
        {
            _items[id] = payload;
        }
    }

    private void Persist()
    {
        lock (_fileLock)
        {
            var snapshot = _items.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(snapshot, JsonOptions));
        }
    }

    private static string CreateId()
    {
        const string alphabet = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        Span<byte> bytes = stackalloc byte[8];
        RandomNumberGenerator.Fill(bytes);

        var chars = new char[8];
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = alphabet[bytes[i] % alphabet.Length];
        }

        return new string(chars);
    }
}