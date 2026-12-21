# Hybrid Logical Clocks: Physical Time with Causal Order

Distributed systems need timestamps, but wall clocks on different machines disagree,
and pure logical clocks (Lamport timestamps) produce numbers with no relation to real
time. A Hybrid Logical Clock (HLC), introduced by Kulkarni et al. in 2014, combines
both: each timestamp is a pair `(l, c)` where `l` tracks physical time as closely as
possible and `c` is a small logical counter that breaks ties and preserves causality.

## The two components

Every node keeps:

- `l` — the largest physical time the node has observed, its own clock or one learned
  from a message.
- `c` — a counter that increments when several events share the same `l`.

The pair `(l, c)` is compared lexicographically: first by `l`, then by `c`. Because `l`
is a physical timestamp (typically milliseconds since the epoch), HLC timestamps can be
stored where wall-clock timestamps were expected, sorted meaningfully, and shown to
humans — while still guaranteeing that if event A causally precedes event B, then
`HLC(A) < HLC(B)`.

## The update rules

Let `pt` be the node's current physical clock reading.

On a local event or sending a message:

```text
l' = max(l, pt)
if l' == l:  c = c + 1     // physical clock did not advance past l
else:        c = 0         // l moved forward to pt
l = l'
timestamp = (l, c)
```

On receiving a message stamped `(l_m, c_m)`:

```text
l' = max(l, l_m, pt)
if l' == l == l_m:  c = max(c, c_m) + 1
elif l' == l:       c = c + 1
elif l' == l_m:     c = c_m + 1
else:               c = 0          // pt is strictly the largest
l = l'
timestamp = (l, c)
```

The receive rule is the heart of it: the receiver's clock jumps at least to the
sender's `l`, so the receive event is stamped after the send event even if the
receiver's physical clock is running behind.

## Worked timeline

Node A's clock is accurate; node B's clock runs 50 ms behind.

1. At physical time 1000, A handles a local event. A's `l` was 990, so
   `l' = max(990, 1000) = 1000`, which is greater than the old `l`, so `c = 0`.
   Event stamped `(1000, 0)`. A sends a message with this timestamp.
2. B receives it. B's physical clock reads 950, and B's state is `l = 900, c = 5`.
   `l' = max(900, 1000, 950) = 1000`. Since `l' == l_m`, `c = c_m + 1 = 1`.
   The receive event is stamped `(1000, 1)` — correctly after `(1000, 0)`, even though
   B's wall clock says 950.
3. B immediately does a local event; its clock now reads 960.
   `l' = max(1000, 960) = 1000`, equal to the old `l`, so `c` increments to 2.
   Stamped `(1000, 2)`. B's `l` stays pinned at 1000 until its physical clock catches
   up, with `c` counting the events in between.
4. Later B's clock reaches 1050. `l' = max(1000, 1050) = 1050 > l`, so `c` resets to 0.
   Stamped `(1050, 0)`, back in sync with physical time.

Every step preserves causal order, and `l` never drifts far from physical time unless
clock skew is large — in which case the drift itself is a useful signal that something
is wrong with a node's clock.

## HLC vs Lamport clocks vs vector clocks

| Property | Lamport | Vector clock | HLC |
| --- | --- | --- | --- |
| Size | One integer | One entry per node | Physical time + counter |
| Close to wall-clock time | No | No | Yes |
| Detects concurrency | No | Yes | No |
| Causal order preserved | Yes | Yes | Yes |

HLC gives up concurrency detection (like Lamport) in exchange for constant size and
physical meaning. If you need to know whether two events were concurrent — for example
to detect conflicting writes — you still need vector clocks or version vectors.

## Where HLC is used

CockroachDB uses HLC timestamps as the version timestamps in its MVCC store, which is
what lets it offer serializable transactions across nodes with loosely synchronised
clocks (it also bounds assumed clock skew, by default 500 ms, and waits out uncertainty
intervals). MongoDB uses a hybrid logical clock for its cluster time and causal
consistency sessions. The pattern fits any system that wants "mostly wall-clock"
timestamps without giving up causality.

One practical caveat: `c` needs enough bits. If many events land on the same `l`
(because the physical clock is coarse or a peer is far ahead), the counter can overflow
its allocated width; implementations either wait for physical time to advance or borrow
bits from `l`. CockroachDB packs `l` and `c` into a single 64-bit value with the
counter in the low bits.

## Key Takeaways

- An HLC timestamp is `(l, c)`: physical time plus a logical counter.
- Send/local: `l = max(l, pt)`, incrementing `c` if `l` did not move.
- Receive: `l = max(l, l_m, pt)` with counter rules that stamp the receive after the
  send.
- HLC preserves causal order at constant size and stays close to wall-clock time, but
  cannot detect concurrency like vector clocks can.
