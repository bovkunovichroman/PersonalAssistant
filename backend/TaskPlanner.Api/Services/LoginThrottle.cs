using System.Collections.Concurrent;

namespace TaskPlanner.Api.Services;

/// <summary>
/// Brute-force protection for the master PIN: a handful of digits is a small
/// keyspace, so failed attempts per client are counted and temporarily locked out.
/// </summary>
public interface ILoginThrottle
{
    bool IsLocked(string clientKey, out TimeSpan retryAfter);
    void RegisterFailure(string clientKey);
    void Reset(string clientKey);
}

public class LoginThrottle : ILoginThrottle
{
    private const int MaxAttempts = 5;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan AttemptWindow = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<string, Entry> _entries = new();

    private sealed class Entry
    {
        public int Failures;
        public DateTime FirstFailureUtc;
        public DateTime? LockedUntilUtc;
    }

    public bool IsLocked(string clientKey, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;

        if (!_entries.TryGetValue(clientKey, out var entry) || entry.LockedUntilUtc is null)
        {
            return false;
        }

        var remaining = entry.LockedUntilUtc.Value - DateTime.UtcNow;
        if (remaining <= TimeSpan.Zero)
        {
            _entries.TryRemove(clientKey, out _);
            return false;
        }

        retryAfter = remaining;
        return true;
    }

    public void RegisterFailure(string clientKey)
    {
        var entry = _entries.GetOrAdd(clientKey, _ => new Entry { FirstFailureUtc = DateTime.UtcNow });

        lock (entry)
        {
            if (DateTime.UtcNow - entry.FirstFailureUtc > AttemptWindow)
            {
                entry.Failures = 0;
                entry.FirstFailureUtc = DateTime.UtcNow;
                entry.LockedUntilUtc = null;
            }

            entry.Failures++;

            if (entry.Failures >= MaxAttempts)
            {
                entry.LockedUntilUtc = DateTime.UtcNow.Add(LockDuration);
                entry.Failures = 0;
                entry.FirstFailureUtc = DateTime.UtcNow;
            }
        }
    }

    public void Reset(string clientKey) => _entries.TryRemove(clientKey, out _);
}
