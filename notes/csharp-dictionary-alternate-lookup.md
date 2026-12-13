# Dictionary Alternate Lookup in .NET 9

Looking up a `Dictionary<string, TValue>` normally requires a `string` key. If your key arrives as a slice of a larger buffer — parsing headers, tokens, or CSV fields — you had to allocate a new string just to probe the dictionary. .NET 9 fixes this with alternate lookup: probe with a `ReadOnlySpan<char>` without allocating.

## Span Lookup Without Allocating

`Dictionary<string, TValue>` now implements support for `IAlternateEqualityComparer<ReadOnlySpan<char>, string>` through the built-in string comparers, and you access it via `GetAlternateLookup`:

```csharp
var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["Content-Type"] = "application/json",
    ["Accept"] = "text/html",
};

ReadOnlySpan<char> line = "content-type: text/plain".AsSpan();
ReadOnlySpan<char> name = line[..line.IndexOf(':')]; // "content-type", no alloc

var lookup = headers.GetAlternateLookup<ReadOnlySpan<char>>();

if (lookup.TryGetValue(name, out string? value))
    Console.WriteLine(value); // application/json
```

The lookup object also offers `ContainsKey`, an indexer getter, and `TryAdd` — note `TryAdd` with a span must materialise a `string` key when it actually inserts, which it does for you.

## How It Works

The mechanism is `IAlternateEqualityComparer<TAlternate, TKey>`:

```csharp
public interface IAlternateEqualityComparer<in TAlternate, TKey>
    : IEqualityComparer<TKey>
{
    bool Equals(TAlternate alternate, TKey other);
    int GetHashCode(TAlternate alternate);
    TKey Create(TAlternate alternate);
}
```

The contract that makes it correct: `GetHashCode(alternate)` must equal the hash code of the equivalent `TKey`, and `Equals(alternate, key)` must agree with key equality. `Create` converts the alternate into a real key when an insertion happens. The dictionary must be constructed with a comparer that implements this interface for your alternate type, otherwise `GetAlternateLookup<TAlternate>()` throws `InvalidOperationException`.

## A Custom Alternate Comparer

Suppose keys are stored as `int` IDs but lookups arrive as text. An alternate comparer can parse-and-compare without changing the dictionary's key type:

```csharp
sealed class IntTextComparer : IAlternateEqualityComparer<ReadOnlySpan<char>, int>
{
    public bool Equals(int x, int y) => x == y;
    public int GetHashCode(int obj) => obj.GetHashCode();

    public bool Equals(ReadOnlySpan<char> alternate, int other)
        => int.TryParse(alternate, out int parsed) && parsed == other;

    public int GetHashCode(ReadOnlySpan<char> alternate)
        => int.TryParse(alternate, out int parsed)
            ? parsed.GetHashCode()
            : 0; // unparseable text matches nothing; hash is arbitrary but stable

    public int Create(ReadOnlySpan<char> alternate) => int.Parse(alternate);
}

var byId = new Dictionary<int, string>(new IntTextComparer()) { [42] = "answer" };
var lookup = byId.GetAlternateLookup<ReadOnlySpan<char>>();
Console.WriteLine(lookup.TryGetValue("42".AsSpan(), out var v) ? v : "miss");
```

The hash-code consistency rule is the part to get right: for any alternate that equals a key, both hash codes must match, or the probe looks in the wrong bucket and silently misses.

## When to Use It

- Parsers and protocol code where keys are slices of a rented buffer.
- Hot paths where profiling shows string allocations from dictionary probes.
- Case-insensitive span lookups, which previously forced `ToString()` first.

For ordinary code with a `string` already in hand, plain `TryGetValue` is simpler and just as fast.

## Pitfalls

- The dictionary's comparer must implement the alternate interface for the exact alternate type you request, or `GetAlternateLookup` throws.
- A buggy `GetHashCode(alternate)` causes silent misses, not exceptions — test alternate lookups against known keys.
- `TryAdd` via a span allocates the key string on insert; that is unavoidable and correct, but do not expect zero allocation on the insert path.
- This is .NET 9+; the same pattern exists for `HashSet<T>` via `GetAlternateLookup` as well.

## Key Takeaways

- `GetAlternateLookup<ReadOnlySpan<char>>()` probes a string dictionary with a span — no string allocation on lookup.
- It works through `IAlternateEqualityComparer<TAlternate, TKey>`.
- Alternate hash codes must match the equivalent key's hash code.
- `Create` materialises a real key only when inserting.
- Ideal for parsers; unnecessary when you already have the string.
