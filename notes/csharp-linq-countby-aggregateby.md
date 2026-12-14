# C# LINQ CountBy and AggregateBy (.NET 9)

.NET 9 added two LINQ operators, `Enumerable.CountBy` and `Enumerable.AggregateBy`, for the very common "group by a key and reduce each group to one value" pattern. Before them, counting by key meant `GroupBy(...).Select(g => (g.Key, g.Count()))`, which materializes every group even though you only wanted a number.

## CountBy

```csharp
public static IEnumerable<KeyValuePair<TKey, int>> CountBy<TSource, TKey>(
    this IEnumerable<TSource> source,
    Func<TSource, TKey> keySelector);
```

```csharp
var orders = new[]
{
    new Order("Pending"), new Order("Shipped"),
    new Order("Pending"), new Order("Delivered"), new Order("Pending"),
};

foreach (var (status, count) in orders.CountBy(o => o.Status))
    Console.WriteLine($"{status}: {count}");
// Pending: 3, Shipped: 1, Delivered: 1 (order not guaranteed)
```

An overload accepts an `IEqualityComparer<TKey>` for custom key equality, e.g. case-insensitive string keys. Results are `KeyValuePair<TKey, int>`, so deconstruction works as shown.

## AggregateBy

`AggregateBy` generalizes the idea: each key gets an accumulator built from a seed and a fold function.

```csharp
public static IEnumerable<KeyValuePair<TKey, TAccumulate>> AggregateBy<TSource, TKey, TAccumulate>(
    this IEnumerable<TSource> source,
    Func<TSource, TKey> keySelector,
    TAccumulate seed,
    Func<TAccumulate, TSource, TAccumulate> func);
```

```csharp
// Total revenue per customer.
var totals = orders.AggregateBy(
    o => o.CustomerId,
    seed: 0m,
    (total, o) => total + o.Amount);
```

There is also an overload taking a `seedSelector` (`Func<TKey, TAccumulate>`) when the starting value depends on the key, plus comparer overloads. The accumulator function receives the running value and the next element — same shape as `Enumerable.Aggregate`.

## Why Not Just GroupBy?

`GroupBy` builds a grouping object holding every element of each group, because callers may enumerate the elements. `CountBy` and `AggregateBy` never store the elements: they stream the source once, keeping only one accumulator per key in a dictionary. That means less allocation and no temptation to enumerate a group twice. If you actually need the elements themselves, `GroupBy` is still the right tool.

Both operators are deferred like other LINQ operators — nothing runs until you enumerate — but enumeration consumes the whole source before yielding results, since a key's final count is only known at the end.

## Pitfalls

- These require .NET 9; they do not exist in .NET 8 or earlier, and there is no `IQueryable` version — they are LINQ-to-Objects only, so EF Core queries cannot use them.
- Result order follows first-seen key order in practice, but that is not a documented guarantee; sort explicitly if order matters.
- The shared `seed` value is used as the starting accumulator for every key. With a mutable reference-type seed, all keys would share one object — use the `seedSelector` overload to create a fresh accumulator per key.
- Keys must be non-null; a null key throws `ArgumentNullException` during enumeration.

## Key Takeaways

- `CountBy(keySelector)` (.NET 9) counts elements per key without materializing groups.
- `AggregateBy(keySelector, seed, func)` folds each key's elements into one accumulator.
- Both stream the source once and keep only per-key state, unlike `GroupBy`.
- LINQ-to-Objects only — no EF Core translation, and not available before .NET 9.
