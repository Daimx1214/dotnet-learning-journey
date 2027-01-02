# Lamport Timestamps and Logical Clocks

Wall clocks on different machines drift, so "which event happened first?" cannot always be answered from physical time. A Lamport timestamp is a simple integer counter per process that captures causal order: if event A could have influenced event B, then A's timestamp is smaller than B's. It gives a partial order consistent with causality without needing synchronized clocks.

## How It Works

- Each process keeps a counter, starting at 0.
- Before a local event, the process increments its counter and stamps the event with the new value.
- When sending a message, the sender attaches its current counter value.
- On receiving a message, the receiver sets its counter to `max(local, received) + 1` and stamps the receive event with that value.
- If event A happens-before event B (same process order, or a send/receive pair, transitively), then `timestamp(A) < timestamp(B)`.
- The converse is false: `timestamp(A) < timestamp(B)` does not prove A caused B; they may be concurrent.
- Ties between processes are broken deterministically, for example by process id, when a total order is needed.

## Worked Example

Two processes, P1 and P2, both start with counter 0.

- P1 does local event `a`: counter becomes 1, so `a` is stamped 1.
- P1 does local event `b` and sends message `m`: counter becomes 2, so `b` and `m` carry timestamp 2.
- Meanwhile P2 does local event `c`: its counter becomes 1, so `c` is stamped 1.
- P2 receives `m`: its counter becomes `max(1, 2) + 1 = 3`, so the receive is stamped 3.
- P2 sends a reply: counter becomes 4, so the reply carries timestamp 4.
- P1 receives the reply: its counter becomes `max(2, 4) + 1 = 5`.

The stamps respect causality: `a (1) < b (2) < receive on P2 (3) < reply (4) < receive on P1 (5)`. Note `c (1)` and `a (1)` are concurrent; equal stamps correctly refuse to order them.

## Code Sketch

```csharp
public sealed class LamportClock
{
    private int _counter;

    public int Tick() => ++_counter;                 // local event or send

    public int OnReceive(int receivedTimestamp)
    {
        _counter = Math.Max(_counter, receivedTimestamp) + 1;
        return _counter;
    }
}

// P1: clock.Tick() -> 1 (a), clock.Tick() -> 2 (b, send m)
// P2: clock.Tick() -> 1 (c), clock.OnReceive(2) -> 3
// P2: clock.Tick() -> 4 (reply); P1: clock.OnReceive(4) -> 5
```

- Lamport timestamps cannot detect concurrency; vector clocks are needed for that.
- The counter says nothing about real elapsed time, so it cannot answer "how long ago?".
- In a long-lived system the counter grows without bound, so use a wide integer type.

## Key Takeaways

- A Lamport clock is one integer per process, updated by increment and `max + 1` on receive.
- It guarantees: causality implies increasing timestamps, never the reverse.
- It is the foundation for ordering in replicated logs, debugging distributed traces, and later clock designs.
