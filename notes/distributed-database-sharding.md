# Database Sharding

Sharding splits one logical dataset across several database nodes, called shards, so storage and write load scale beyond a single machine. Each row lives on exactly one shard, chosen by a shard key. It is horizontal partitioning across machines, as opposed to replication, where every node holds a copy of the same data.

## How It Works

- Pick a shard key present on most queries, such as `user_id` or `tenant_id`.
- A routing function maps the key to a shard, for example `hash(user_id) mod shardCount` or a key-range lookup.
- Queries that include the shard key go to one shard and stay fast.
- Queries without the shard key fan out to every shard and merge results, which is slower and costlier.
- Joins and transactions across shards are hard; most systems avoid them or accept weaker guarantees.
- Adding shards later means moving data, so resharding strategy matters from day one.
- Each shard is usually replicated internally for availability, combining sharding with replication.

## Worked Example

Suppose there are 12,000,000 users and 4 shards, routed by `user_id mod 4`.

- Ideal balance: `12,000,000 / 4 = 3,000,000` users per shard.
- User 101 goes to shard `101 mod 4 = 1`; user 102 to shard 2; 103 to shard 3; 104 to shard 0.
- Users 105 to 108 repeat the pattern: shards 1, 2, 3, 0 respectively.
- Now grow from 4 to 8 shards using plain modulo: of 10,000 sample ids, 5,000 (50.0%) change shard, because `id mod 4` differs from `id mod 8` for half the ids.
- With consistent hashing instead, adding a 5th node to 4 moves roughly `1/5 = 20%` of keys, far less churn.

The lesson: the routing function decides how painful growth is, not just today's balance.

## Code Sketch

```csharp
public static int ShardFor(long userId, int shardCount)
{
    // Use a stable hash in production; modulo shows the idea.
    long hash = userId * 2654435761L;          // Knuth multiplicative hash
    return (int)((hash & long.MaxValue) % shardCount);
}

// ShardFor(101, 4) and friends spread ids across shards 0..3.
// A query with user_id routes to one shard; without it, fan out to all.
```

- A bad shard key creates hot shards; one huge tenant can overload a single node.
- Cross-shard uniqueness (for example global usernames) needs extra coordination.
- Resharding while live requires dual writes or a migration tool, not just a config change.

## Key Takeaways

- Sharding scales storage and writes by splitting data; replication scales reads and availability by copying it.
- The shard key is the most important design decision and is painful to change later.
- Prefer routing schemes, like consistent hashing, that move little data when shards are added.
