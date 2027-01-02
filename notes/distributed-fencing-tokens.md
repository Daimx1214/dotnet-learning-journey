# Fencing Tokens for Distributed Locks

A distributed lock with a lease can expire while its holder is paused, for example during a long garbage-collection stop. The holder then wakes up believing it still owns the lock and writes stale data over the new owner's work. A fencing token is a monotonically increasing number issued with each lock grant, and the protected resource rejects writes carrying an older token.

## How It Works

- The lock service issues a token that strictly increases on every successful acquisition: 33, then 34, then 35, and so on.
- The client includes its token with every write to the protected resource, such as a storage service or database.
- The resource remembers the highest token it has ever seen.
- A write is accepted only if its token is greater than or equal to that highest seen value; otherwise it is rejected as stale.
- This moves safety from timing assumptions ("my lease probably has not expired") to a check the resource itself enforces.
- The token must come from a source that never goes backwards, even across restarts of the lock service.

## Worked Example

Client A acquires the lock and receives fencing token 33, then pauses for a long time.

- A's lease expires while it is paused, so client B acquires the lock with token 34.
- B writes to storage with token 34; storage records highest seen token as 34 and accepts.
- A wakes up, still believing it holds the lock, and tries to write with token 33.
- Storage compares: `33 >= 34` is false, so A's stale write is rejected.
- Later, client C acquires the lock with token 35; `35 >= 34` is true, so C's writes are accepted and the highest seen becomes 35.

Without fencing, A's late write would silently overwrite B's newer data.

## Code Sketch

```csharp
public sealed class FencedStore
{
    private long _highestTokenSeen;
    private string _value = "";

    public bool Write(long fencingToken, string value)
    {
        if (fencingToken < _highestTokenSeen)
            return false;                    // stale lock holder, reject
        _highestTokenSeen = fencingToken;
        _value = value;
        return true;
    }
}

// Write(34, "B") -> true; Write(33, "A") -> false; Write(35, "C") -> true
```

- Fencing only works if every writer goes through the check; one unfenced path breaks it.
- The resource must persist the highest token durably, or a restart forgets it.
- Tokens protect the resource, but the stale client may still do other harmful work elsewhere.

## Key Takeaways

- Lease expiry plus process pauses makes lock holders unreliable narrators of their own ownership.
- A monotonic fencing token lets the resource itself reject stale writers.
- If you use a distributed lock to protect data, check whether your storage supports fencing.
