# Merge Join vs Hash Join in SQL Server: A Focused Deep-Dive

SQL Server has three physical join algorithms. This note goes deep on two
of them — merge and hash — with small worked tables, because choosing
between them is where most join performance surprises live. (Nested loops
is the third: excellent for small outer inputs with an index seek inside.)

## Merge join: two sorted streams

A merge join requires both inputs **sorted on the join key**. It walks
both streams once, like the merge step of merge sort, so its cost is
linear in the input sizes once sorting is paid for. If indexes already
provide the order, there is no sort at all and merge join is often the
cheapest option for large inputs.

Worked example. Left keys: `1, 3, 3, 7`. Right keys: `3, 3, 4, 7`.

```text
Left 1 vs Right 3  -> 1 < 3, advance left
Left 3 vs Right 3  -> match; both sides have duplicates of 3
Left 3,3 x Right 3,3 -> 2 x 2 = 4 output rows for key 3
Left 7 vs Right 4  -> 4 < 7, advance right
Left 7 vs Right 7  -> match, 1 output row
Total output rows: 4 + 1 = 5
```

The duplicate case is why merge join needs a **worktable** for
many-to-many joins: when both sides repeat a key, one side's matching
rows are spooled so they can be replayed against each duplicate from the
other side. A one-to-many merge join needs no worktable and streams
cleanly.

## Hash join: build, then probe

A hash join needs no ordering. It builds a hash table on the smaller
input (the **build** side), then probes it once per row of the larger
input. Cost is roughly linear too, but it needs a **memory grant** sized
to hold the hash table.

```text
Build side (smaller):  keys 3, 3, 4, 7  -> hash buckets
Probe side:            1 -> no match
                       3 -> matches two build rows
                       3 -> matches two build rows
                       7 -> matches one build row
Total output rows: 2 + 2 + 1 = 5   (same answer, different mechanics)
```

If the memory grant is too small — usually because row estimates were
wrong — the hash table **spills to tempdb**: partitions are written to
disk and processed in passes (a "hash spill" warning in the actual plan).
Spills are the classic hash-join performance cliff, and the fix is
usually better statistics / estimates, not a different join hint.

## When the optimizer picks each

- **Merge join** when both sides are large and already sorted by indexes
  on the join key, or when the output must be sorted anyway (an
  `ORDER BY` the merge order satisfies for free).
- **Hash join** when inputs are large and unsorted, especially with no
  useful index on the join key; it avoids paying two sorts.
- Either can be forced with `OPTION (MERGE JOIN)` / `OPTION (HASH JOIN)`,
  but hints freeze today's data distribution into the query. A hint that
  helps at 10,000 rows can be terrible at 10 million.

## Index hints caution

Forcing an index (`WITH (INDEX(...))`) to feed a merge join is doubly
risky: you are betting on both the join algorithm and the access path.
Prefer fixing the root cause — a missing index on the join key, stale
statistics causing a bad grant, or a predicate that prevents index use —
and let the optimizer re-choose as data grows. Reserve join hints for
diagnosed, measured cases, and re-check them after major data changes.

## Reading the plan

In an actual execution plan, check: join type, whether a Sort operator
feeds the merge join (and its cost), the memory grant vs actual memory
used, and any spill warnings on hash joins or sorts. Those four facts
explain most "this join got slow" reports.

## Key Takeaways

- Merge join needs sorted inputs; with covering indexes it is linear and
  spill-free, but many-to-many keys need a worktable.
- Hash join builds on the smaller input and probes with the larger; it
  needs a memory grant and spills to tempdb when estimates are wrong.
- The optimizer picks based on size, ordering, and indexes — fix
  statistics/indexes before reaching for join or index hints.
