# Exactly-Once Delivery: Why It Doesn't Exist

Vendors advertise "exactly-once delivery," but over an unreliable network it
is impossible in the strict sense. What systems actually deliver is
at-least-once delivery plus idempotent processing, which *behaves* like
exactly-once. Understanding the difference prevents designing on a promise
no broker can keep.

## The Core Problem

When a sender transmits a message and hears nothing back, it cannot tell
which of these happened:

1. The message never arrived.
2. The message arrived and was processed, but the acknowledgement was lost.
3. The message arrived, but the receiver crashed before processing.

Retrying risks a duplicate (case 2); not retrying risks loss (case 1). No
protocol over a network that can drop messages escapes this choice — the
sender can never gain certainty about the receiver's state, because the
confirmation itself travels over the same unreliable network.

## Two Generals Intuition

Two generals must attack at the same time or both die. General A sends a
messenger proposing dawn; B replies "agreed"; A must confirm the reply
arrived, B must confirm the confirmation arrived, and so on forever. Each
message can be lost, so neither side ever reaches certainty, no matter how
many rounds of acknowledgement they add. Distributed agreement over lossy
channels has the same shape: certainty requires one more message, which
itself is uncertain.

## What You Can Actually Build

| Guarantee | Meaning | Cost |
|---|---|---|
| At-most-once | Send once, never retry; may lose messages | Possible loss |
| At-least-once | Retry until acknowledged; may duplicate | Duplicates |
| Effectively-once | At-least-once + idempotent consumer | Dedup state |

The practical recipe is the third row:

- **Producer** retries until the broker acknowledges, using a stable message
  ID (the outbox pattern makes this reliable against crashes).
- **Consumer** deduplicates by that ID — the inbox pattern, or a naturally
  idempotent operation like "set status to Paid" or an upsert keyed by ID.

```csharp
// Naturally idempotent: applying twice = applying once
order.Status = OrderStatus.Paid;

// Not idempotent: applying twice double-charges
account.Balance -= amount;
```

When a broker claims exactly-once (e.g. Kafka transactions), it means
exactly-once *within its own boundaries* — producer-to-broker and
consume-transform-produce inside Kafka. The moment your consumer writes to an
external database or calls an API, you are back to needing idempotency on
your side.

## Key Takeaways

- True exactly-once delivery over an unreliable network is impossible; the
  sender can never distinguish loss from a lost acknowledgement.
- Choose at-least-once delivery and make the consumer idempotent.
- Stable message IDs plus dedup (inbox pattern) give effectively-once
  processing, which is what applications actually need.
- Vendor "exactly-once" claims hold only inside that system's boundaries.
