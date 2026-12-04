# Distributed Locking with Redis in ASP.NET Core

## The Problem

Two instances of your API both try to process the same order, regenerate the same report, or run the same scheduled job. An in-process `lock` only protects one instance; a distributed lock coordinates across all of them using Redis as the shared arbiter. The lock must be safe: only the holder can release it, it must expire if the holder crashes, and it must not be granted to two callers at once.

## The RedLock Pattern

RedLock (by Redis's author, Salvatore Sanfilippo) acquires the same lock on `N` independent Redis instances (usually 5) and requires a majority (quorum = `N/2 + 1`, i.e. 3 of 5). The algorithm: record the start time, try `SET key value NX PX ttl` on each instance, count successes, and only consider the lock acquired if a majority succeeded and the total elapsed time is much smaller than the TTL (leaving a valid lease). Release by deleting the key on all instances, but only if the stored value matches your unique token.

Why the token matters: if instance A holds a lock with TTL 10s, crashes, and the lock expires, instance B acquires it. If A recovers and blindly deletes the key, it deletes B's lock. The unique value (a GUID) plus a Lua script that deletes only when the value matches prevents that.

```csharp
// Acquire: SET key <unique-value> NX PX <ttl-ms> — atomic in Redis.
// Release: Lua script, delete only if the value matches.
const string ReleaseScript = """
    if redis.call("get", KEYS[1]) == ARGV[1] then
        return redis.call("del", KEYS[1])
    else
        return 0
    end
    """;
```

## Using RedLock.net

The `RedLock.net` package implements the algorithm over `StackExchange.Redis`:

```csharp
using RedLockNet;
using RedLockNet.SERedis;
using RedLockNet.SERedis.Configuration;

var multiplexers = new List<RedLockMultiplexer>
{
    new(ConnectionMultiplexer.Connect("redis1:6379")),
    new(ConnectionMultiplexer.Connect("redis2:6379")),
    new(ConnectionMultiplexer.Connect("redis3:6379")),
};

await using var redLockFactory = RedLockFactory.Create(multiplexers);

// Try to hold the lock for up to 10 seconds, retrying for up to 2 seconds.
await using var lockHandle = await redLockFactory.CreateLockAsync(
    resource: "order:42",
    expiry: TimeSpan.FromSeconds(10),
    wait: TimeSpan.FromSeconds(2),
    retry: TimeSpan.FromMilliseconds(100));

if (lockHandle.IsAcquired)
{
    // Only one instance in the whole deployment runs this block.
    await ProcessOrderAsync(42);
}
// The lock is released (or expires) when the handle is disposed.
```

`CreateLockAsync` returns even when the lock was not acquired — always check `IsAcquired`. `IDistributedLock` is the abstraction in newer libraries; RedLock.net's factory plays that role here. For a single Redis instance (not a RedLock quorum), the same `SET NX PX` + Lua release pattern works and is what most applications actually use.

## Worked Example: Lease, Clock Drift and Fencing

Setup: 5 Redis instances, quorum 3, TTL 10 seconds. Instance A starts acquiring at `t = 0` and gets 3 successes by `t = 0.4s`. Elapsed 0.4s is far less than the 10s TTL, so A holds a valid lease of roughly 9.6s. If A's clock runs fast and B's runs slow, the drift matters: RedLock's safety margin subtracts the elapsed time plus a small drift allowance from the TTL, so a lock is only treated as valid while `ttl - elapsed - drift > 0`.

Fencing tokens solve the stale-holder problem that expiry alone cannot: give each lock acquisition a monotonically increasing token (e.g. from Redis `INCR`), and pass the token to the protected resource (database, storage). The resource rejects writes with a token lower than the highest it has seen. Sequence: A acquires token 7, stalls; its lease expires; B acquires token 8 and writes; A wakes up and tries to write with token 7 — rejected. Without fencing, A's stale write would silently overwrite B's.

## Pitfalls

- **Lock held longer than the TTL**: if the protected work takes 12s but the TTL is 10s, another instance acquires the lock mid-work. Either set a generous TTL, extend the lease with a background renewal (RedLock.net does this with `CreateLockAsync` + lock extension), or break the work into smaller steps.
- **GC pauses and clock jumps**: a long GC pause can make a holder exceed its lease without knowing it. Fencing tokens are the only robust defence for writes.
- **Redis is AP, not CP**: RedLock is safe under the assumption that instances fail independently and clocks are roughly synchronised. If you need strict consensus, use a CP store (etcd, Consul, ZooKeeper) instead.
- **Do not use `SETNX` + separate `EXPIRE`**: the two commands are not atomic — a crash between them leaves a lock with no expiry. Always use the single `SET ... NX PX` command.

## Key Takeaways

- A distributed lock needs a unique owner token, an expiry, and a release that checks the token (Lua script), otherwise a stale holder deletes another instance's lock.
- RedLock acquires the same key on 5 Redis instances and needs a quorum of 3, counting the lock valid only if acquired well within its TTL.
- Always check `IsAcquired` after `CreateLockAsync`; a failed acquisition returns a handle, not an exception.
- Fencing tokens (monotonically increasing, checked by the protected resource) are the only robust defence against a stale holder writing after its lease expired.
- Use `SET key value NX PX ttl` atomically; never `SETNX` followed by a separate `EXPIRE`.
