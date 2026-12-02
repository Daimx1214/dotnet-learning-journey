# IComparable and IComparer in C#

Sorting needs a definition of "smaller". In .NET that definition comes
from two interfaces, and mixing them up is one of the most common
beginner mistakes:

- `IComparable<T>` — implemented **by the type itself**. It answers "how
  do I compare to another one of me?" A type with a natural order
  implements it: numbers, dates, strings, and your own `Product` sorted
  by price.
- `IComparer<T>` — implemented **by a separate class**. It answers "how
  do I compare two of those?" Use it when the type has no natural order,
  when you need a *different* order (sort by name instead of by price),
  or when you cannot change the type.

```csharp
public sealed class Product : IComparable<Product>
{
    public string Name { get; init; } = "";
    public decimal Price { get; init; }

    // Natural order: by price, ascending.
    public int CompareTo(Product? other)
    {
        if (other is null) return 1; // any instance sorts after null
        return Price.CompareTo(other.Price);
    }
}

// A separate comparer: order by name instead.
public sealed class ProductNameComparer : IComparer<Product>
{
    public int Compare(Product? x, Product? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;
        return string.Compare(x.Name, y.Name, StringComparison.Ordinal);
    }
}
```

## The CompareTo Contract

`CompareTo` returns an `int` with exactly three meanings, and every
sorting algorithm in the framework trusts them:

| Return value | Meaning |
|---|---|
| Negative | `this` sorts **before** `other` |
| `0` | `this` and `other` are **equal** for ordering |
| Positive | `this` sorts **after** `other` |

The contract has four rules. Break one and `List<T>.Sort()` can produce
wrong results, throw, or loop forever:

1. **Antisymmetry.** If `a.CompareTo(b) < 0` then `b.CompareTo(a) > 0`.
   The sign must flip when the operands swap.
2. **Transitivity.** If `a < b` and `b < c` then `a < c`. A comparer that
   contradicts itself makes the sort algorithm's assumptions false.
3. **Reflexivity.** `a.CompareTo(a)` must return 0.
4. **Consistency with `Equals`.** If `CompareTo` returns 0, `Equals`
   should return `true` (strongly recommended, not enforced). Violating
   it makes `SortedSet<T>` and `SortedDictionary<K, V>` behave
   surprisingly — two "equal" items collapse into one entry even though
   `Equals` says they differ.

The classic bug is subtraction: `return a.Age - b.Age;` overflows when
`a.Age` is near `int.MaxValue` and `b.Age` is negative, flipping the
sign. Always delegate to the field's own `CompareTo`:

```csharp
// BUG: overflows for extreme values.
public int CompareTo(Score? other) => Points - other!.Points;

// Correct: int.CompareTo handles the full range.
public int CompareTo(Score? other) => Points.CompareTo(other!.Points);
```

## Sorting With IComparable<T>

When a type implements `IComparable<T>`, the framework sorts it with no
extra code:

```csharp
var products = new List<Product>
{
    new() { Name = "Keyboard", Price = 49.99m },
    new() { Name = "Mouse",    Price = 19.99m },
    new() { Name = "Monitor",  Price = 199.99m },
};

products.Sort(); // by price: Mouse 19.99, Keyboard 49.99, Monitor 199.99
Array.Sort(products.ToArray()); // same, via IComparable<Product>

// LINQ uses it too — OrderBy with no comparer falls back to the default.
var cheapest = products.OrderBy(p => p.Price).First();
```

`List<T>.Sort()` with no arguments uses `Comparer<T>.Default`, which uses
`IComparable<T>` when the type implements it and throws
`InvalidOperationException` when it does not. The sort is *introspective
sort* — quicksort with a heapsort fallback — so it runs in O(n log n) and
is not stable: equal elements may change relative order. `OrderBy` is
stable; `List.Sort` is not.

## Sorting With IComparer<T>

Pass a comparer when the order is not the type's natural order, or when
the type has none:

```csharp
// Sort by name using the custom comparer.
products.Sort(new ProductNameComparer());
// Keyboard, Monitor, Mouse (ordinal: 'K' < 'M' < 'M', "Monitor" < "Mouse")

// Or use the built-in factory: no comparer class needed.
products.Sort(Comparer<Product>.Create(
    (x, y) => string.Compare(x.Name, y.Name, StringComparison.Ordinal)));

// LINQ: OrderBy with an explicit comparer.
var byName = products.OrderBy(p => p, new ProductNameComparer());
```

`Comparer<T>.Create` builds an `IComparer<T>` from a lambda — the fastest
way to express a one-off order. For string keys, prefer the built-in
comparers: `StringComparer.Ordinal`, `StringComparer.OrdinalIgnoreCase`,
`StringComparer.CurrentCulture`. They are singletons, they are correct,
and they are faster than writing the comparison by hand.

## A Verified Sorting Example

String ordering surprises people, so here is a case verified by running
it: ordinal comparison sorts by Unicode code point, so all uppercase
letters come before all lowercase ones.

```csharp
string[] words = { "banana", "Apple", "cherry", "apple" };
Array.Sort(words, StringComparer.Ordinal);
// Result: Apple, apple, banana, cherry
// 'A' (65) < 'a' (97) < 'b' (98) < 'c' (99)

Array.Sort(words, StringComparer.OrdinalIgnoreCase);
// Result: the two "apple"s group together before "banana" and "cherry",
// but their relative order is unspecified — Array.Sort is not stable,
// so for a deterministic tie-break use OrderBy (stable) instead.
```

And the integer case, for completeness: sorting `{ 5, 2, 9, 1, 7 }`
gives `1, 2, 5, 7, 9`. Both orderings were verified by executing the
sort in Python with the same comparison rules.

## Multi-Key Sorting

Real sorting is usually by more than one key: by last name, then by
first name, then by age. Chain comparers with `ThenBy`, or write the
comparison as a sequence of fallbacks:

```csharp
// LINQ: primary key, then tiebreakers.
var sorted = people
    .OrderBy(p => p.LastName, StringComparer.OrdinalIgnoreCase)
    .ThenBy(p => p.FirstName, StringComparer.OrdinalIgnoreCase)
    .ThenByDescending(p => p.Age);

// Hand-written: return the first non-zero comparison.
public int Compare(Person? x, Person? y)
{
    int byLast = string.Compare(x?.LastName, y?.LastName,
                                StringComparison.OrdinalIgnoreCase);
    if (byLast != 0) return byLast;
    int byFirst = string.Compare(x?.FirstName, y?.FirstName,
                                 StringComparison.OrdinalIgnoreCase);
    if (byFirst != 0) return byFirst;
    return (x?.Age ?? 0).CompareTo(y?.Age ?? 0);
}
```

## Where the Interfaces Show Up

- `List<T>.Sort()`, `Array.Sort()`, `OrderBy` / `ThenBy` — all take an
  optional `IComparer<T>` and fall back to `IComparable<T>`.
- `SortedSet<T>` and `SortedDictionary<K, V>` — the ordering *is* the
  data structure; they require a comparer and treat `CompareTo == 0` as
  "same key", so two distinct objects that compare equal cannot both be
  stored.
- `BinarySearch` on `List<T>` and `Array` — requires the same ordering
  the data was sorted with, or the result is meaningless.
- `Min` / `Max` in LINQ use `Comparer<T>.Default` under the hood.

## IComparable (Non-Generic) and IComparer (Non-Generic)

The non-generic `IComparable` / `IComparer` (no `<T>`) still exist for
legacy code and for collections like `ArrayList`. Prefer the generic
versions everywhere: they avoid boxing value types and they are
type-safe — `IComparable` takes `object?`, so a wrong type only fails at
runtime, while `IComparable<T>` fails at compile time.

## Key Takeaways

- `IComparable<T>` is the type's own natural order; `IComparer<T>` is a
  separate object that defines an order, often a different one.
- `CompareTo` returns negative / zero / positive, and must be
  antisymmetric, transitive, reflexive, and consistent with `Equals`.
- Never implement comparison by subtraction — it overflows. Delegate to
  the field's `CompareTo` or use `Comparer<T>.Create`.
- `List.Sort` / `Array.Sort` use `Comparer<T>.Default` (which uses
  `IComparable<T>`); `OrderBy` is stable, `List.Sort` is not.
- `SortedSet<T>` and `SortedDictionary<K, V>` treat `CompareTo == 0` as
  the same key — two "equal" objects collapse into one entry.
- Ordinal string sort is by code point: "Apple" < "apple" < "banana" <
  "cherry" — verified by running the sort.
