using System.Collections.Concurrent;

namespace StudentTaskTracker.Services;

public class LoginThrottle
{
    private const int MaxFailures = 5;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);
    private readonly ConcurrentDictionary<string, (int Count, DateTime FirstUtc)> failures = new();

    public bool IsLocked(string key)
    {
        if (!failures.TryGetValue(key, out var entry)) return false;
        if (DateTime.UtcNow - entry.FirstUtc > Window)
        {
            failures.TryRemove(key, out _);
            return false;
        }
        return entry.Count >= MaxFailures;
    }

    public void Fail(string key)
    {
        failures.AddOrUpdate(
            key,
            _ => (1, DateTime.UtcNow),
            (_, old) => DateTime.UtcNow - old.FirstUtc > Window ? (1, DateTime.UtcNow) : (old.Count + 1, old.FirstUtc));
    }

    public void Reset(string key) => failures.TryRemove(key, out _);
}
