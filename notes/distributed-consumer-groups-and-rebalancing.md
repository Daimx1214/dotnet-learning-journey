# Consumer Groups and Rebalancing

In Kafka-style systems, a topic is split into partitions, and
consumers read in groups. A consumer group is a set of consumers
cooperating to read one topic: the partitions are divided among the
group members, so the group as a whole reads the full topic while
each member handles a subset. This is how consumption scales
horizontally — up to the number of partitions.

## Partition Assignment

The core rule: within one group, each partition is assigned to
exactly one consumer at a time. That guarantees records in a
partition are processed in order by a single consumer. Different
groups are independent — a billing group and an analytics group each
receive every record.

```text
Topic "orders", 6 partitions. Group "billing", 3 consumers:

Consumer A -> partitions 0, 1
Consumer B -> partitions 2, 3
Consumer C -> partitions 4, 5

A 4th consumer joining the group would take some partitions over;
a 7th consumer would sit idle, because there are only 6 partitions.
```

So the partition count caps group parallelism. Choose it with
headroom, since increasing partitions later changes key-to-partition
mapping and breaks per-key ordering for existing keys.

## Rebalancing

Assignment is not static. A rebalance redistributes partitions when:

- a consumer joins or leaves the group (deploy, scale-out, crash),
- a consumer stops sending heartbeats within `session.timeout.ms`,
- a consumer takes longer than `max.poll.interval.ms` between polls
  (usually a slow batch), so the coordinator assumes it is stuck,
- the topic's partition count changes.

During a classic **eager** rebalance, every consumer revokes all its
partitions, then receives a fresh assignment — a stop-the-world
pause for the whole group. **Cooperative** rebalancing (the
cooperative-sticky assignor) only revokes the partitions that
actually need to move, in rounds, so unaffected consumers keep
processing. Sticky assignment also tries to keep partitions with
their previous owner, preserving local caches and state.

## Offsets, Commits, and Duplicates

Each group stores a committed offset per partition: "processed up
to here". If a consumer crashes, its partitions move to another
member, which resumes from the last committed offset.

When you commit decides your delivery guarantee:

- Commit **after** processing (the normal choice): a crash between
  processing and committing replays those records — at-least-once
  delivery, so handlers must be idempotent.
- Commit **before** processing: a crash loses records —
  at-most-once.
- Auto-commit on a timer commits whatever was polled, which can
  silently skip unprocessed records after a crash; manual commits
  after successful processing are safer.

Duplicates also appear during rebalances: a partition revoked
mid-batch gets reprocessed by its new owner from the last commit.

## Consumer Lag

Lag is the distance between the newest record in a partition (log
end offset) and the group's committed offset. Growing lag means
consumers cannot keep up with producers — the fix is more consumers
(if partitions allow), faster processing, or larger batches, not
more producers' patience. Lag per partition, not just total, matters:
one hot partition can lag while the rest are caught up.

## Key Takeaways

- Within a group each partition belongs to one consumer, so
  partition count caps consumption parallelism and preserves
  per-partition order.
- Rebalances happen on joins, leaves, heartbeat loss, and slow
  polling; cooperative rebalancing avoids pausing the whole group.
- Committing offsets after processing gives at-least-once delivery,
  so consumers must handle duplicates idempotently.
- Watch consumer lag per partition to see whether the group is
  keeping up with producers.
