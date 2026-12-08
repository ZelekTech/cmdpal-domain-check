using System.Collections.Concurrent;

namespace DomainCheck.Core;

public sealed class MemoryTtlCache<TKey, TValue>
    where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, Entry> _items = new();
    private readonly TimeSpan _ttl;

    public MemoryTtlCache(TimeSpan ttl)
    {
        _ttl = ttl;
    }

    public bool TryGet(TKey key, out TValue value)
    {
        if (_items.TryGetValue(key, out var entry) && entry.ExpiresAt > DateTimeOffset.UtcNow)
        {
            value = entry.Value;
            return true;
        }

        value = default!;
        return false;
    }

    public void Set(TKey key, TValue value)
    {
        _items[key] = new Entry(value, DateTimeOffset.UtcNow.Add(_ttl));
    }

    private readonly record struct Entry(TValue Value, DateTimeOffset ExpiresAt);
}
