# Count-Min Sketch

A **Count-Min Sketch** is a probabilistic data structure that estimates how often items appear in a stream, using a tiny, fixed amount of memory. It answers "how many times have I seen X?" approximately — never underestimating, and overestimating by only a bounded amount. It is the standard tool when the stream is too large to count exactly.

## The Structure: d Hash Functions x w Counters

The sketch is a table of `d` rows and `w` columns of counters, plus `d` independent hash functions. Each hash function maps an item to one column in its row.

```text
            column 0   1   2   ...   w-1
  hash h1 |    3    0   7         1
  hash h2 |    0    5   2         4
  hash h3 |    2    1   0         6
  ...
  hash hd |    1    4   3         2
```

## Add and Query

```csharp
public sealed class CountMinSketch
{
    private readonly int _d;
    private readonly int _w;
    private readonly int[,] _table;
    private readonly Func<string, int>[] _hashes;

    public CountMinSketch(int d, int w, Func<string, int>[] hashes)
    {
        _d = d; _w = w; _hashes = hashes;
        _table = new int[d, w];
    }

    // Add: increment one counter per row, at the column each hash picks.
    public void Add(string item, int count = 1)
    {
        for (int i = 0; i < _d; i++)
        {
            int column = Math.Abs(_hashes[i](item)) % _w;
            _table[i, column] += count;
        }
    }

    // Query: the estimate is the MINIMUM across rows.
    // Every row's counter is the true count plus collisions, so the
    // smallest one is the closest to the truth.
    public int Estimate(string item)
    {
        int min = int.MaxValue;
        for (int i = 0; i < _d; i++)
        {
            int column = Math.Abs(_hashes[i](item)) % _w;
            min = Math.Min(min, _table[i, column]);
        }
        return min;
    }
}
```

## The Error Bound

With `w = e / epsilon` columns and `d = ln(1 / delta)` rows, the sketch guarantees:

> **estimate >= true count**, and **estimate - true count <= epsilon * N** with probability at least **1 - delta**, where N is the total number of items added.

Two things make this work: each row's counter can only be inflated by hash collisions with other items, and taking the minimum across `d` independent rows makes it very unlikely that *every* row is badly collided.

## Worked Numbers

Choose epsilon = 0.01 (error at most 1% of the stream) and delta = 0.01 (99% confidence):

```text
w = e / epsilon = 2.71828 / 0.01 = 271.8  ->  272 columns
d = ln(1 / delta) = ln(100) = 4.605      ->  5 rows

Memory = 272 x 5 counters x 4 bytes = 5,440 bytes ≈ 5.3 KB
```

For about 5 KB of memory you can estimate frequencies in a stream of millions of items with error at most 1% of the total stream size, 99% of the time. An exact dictionary for the same stream could need hundreds of megabytes. Doubling the accuracy (epsilon 0.005) doubles the width, not the memory exponentially — the cost grows linearly in `1 / epsilon` and logarithmically in `1 / delta`.

## Never Underestimates

This is the sketch's most useful property in practice. Because every `Add` increments the counters an item hashes to, the queried counter always includes at least the item's own increments:

```csharp
// After adding "login" 10 times and "click" 3 times:
sketch.Estimate("login");  // >= 10 — never 9, never 0.
sketch.Estimate("never-seen");  // may be > 0 (collisions), but that only ever overestimates.
```

So a sketch can safely answer "has this item appeared at least K times?" — a `false` answer is always correct, and a `true` answer is correct with probability 1 - delta.

## Use Cases

- **Heavy hitters**: find the most frequent items in a stream (top URLs, top IPs, trending hashtags) by tracking candidates and verifying them against the sketch.
- **Stream processing**: frequency estimation in Kafka/Flink pipelines where keeping a full counter map is infeasible.
- **Cache admission**: admit an item to cache only if the sketch says it has been seen several times, filtering one-hit wonders.
- **Network monitoring**: per-flow packet counts on a router with kilobytes of SRAM.
- **Anomaly detection**: flag items whose estimated frequency suddenly spikes.

## Choosing Epsilon and Delta

Pick epsilon from how much error you can tolerate relative to the stream size, and delta from how much risk you accept:

```csharp
// Helper: size a sketch from the guarantees you need.
public static (int Width, int Depth) SizeFor(double epsilon, double delta)
{
    int w = (int)Math.Ceiling(Math.E / epsilon);       // e / epsilon
    int d = (int)Math.Ceiling(Math.Log(1.0 / delta));  // ln(1 / delta)
    return (w, d);
}

SizeFor(0.01, 0.01);   // (272, 5)  — 5.3 KB
SizeFor(0.001, 0.01);  // (2719, 5) — ~53 KB, 10x tighter error
SizeFor(0.01, 0.001);  // (272, 7)  — ~7.4 KB, 10x more confidence
```

Tightening epsilon is expensive (linear in memory); tightening delta is cheap (logarithmic). When in doubt, buy confidence first — going from 99% to 99.9% costs two extra rows.

## Count-Min Sketch vs Bloom Filter

Both are small probabilistic structures, but they answer different questions: a Bloom filter answers **membership** ("have I seen X?") with possible false positives, while a Count-Min Sketch answers **frequency** ("how many times have I seen X?") with a one-sided overestimate. If you only need to know whether an item appeared, a Bloom filter uses less memory; if you need counts or heavy hitters, the sketch is the tool.

## Key Takeaways

- A Count-Min Sketch is a d x w table of counters with one hash function per row; Add increments one counter per row, Query takes the minimum.
- The estimate never underestimates the true count; overestimation is bounded by epsilon * N with probability 1 - delta.
- Width w = e / epsilon and depth d = ln(1 / delta): epsilon = 0.01, delta = 0.01 gives w = 272, d = 5, about 5.3 KB of memory.
- Accuracy costs memory linearly in 1 / epsilon, so halving the error only doubles the width.
- Because it never underestimates, a sketch can definitively rule items out ("seen fewer than K times") but only probabilistically confirm them.
- It fits heavy hitters, stream processing, cache admission, and network monitoring — anywhere exact counting is too expensive.
