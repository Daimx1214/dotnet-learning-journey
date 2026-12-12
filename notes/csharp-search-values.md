# SearchValues and Fast Searching in .NET

`SearchValues<T>`, added in .NET 8, precomputes an optimized lookup
structure for a fixed set of values so that searching a span for any
of them is much faster than a hand-written loop. It shines in parsers
and text processing.

## Creating a SearchValues

Create one once, store it in a static readonly field, and reuse it.
Creation does the expensive analysis; each search then uses the best
strategy for that set, including vectorized instructions where the
hardware supports them.

```csharp
using System.Buffers;

private static readonly SearchValues<char> Separators =
    SearchValues.Create(",;|");
```

`SearchValues.Create` has overloads for `char`, `byte`, and, since
.NET 9, string sets for substring searches.

## Searching with IndexOfAny

Span extension methods accept a `SearchValues<T>` directly.

```csharp
ReadOnlySpan<char> line = "name;age,city";
int index = line.IndexOfAny(Separators);
Console.WriteLine(index); // 4, the ';' after "name"
```

`ContainsAny`, `IndexOfAnyExcept`, and `LastIndexOfAny` follow the
same pattern, which makes tokenizer loops concise.

```csharp
private static readonly SearchValues<char> Digits =
    SearchValues.Create("0123456789");

bool hasDigit = "abc123".AsSpan().ContainsAny(Digits); // true
```

## When It Beats Alternatives

For a single character, `IndexOf(char)` is already optimized. For a
handful of values, `IndexOfAny` with a small span can be fine. The
win grows with larger sets, such as all ASCII punctuation or a set of
reserved bytes in a protocol, where a naive loop checks every value
for every position.

## Pitfalls and When to Use

- Do not call `SearchValues.Create` inside a hot loop; the setup cost
  wipes out the search savings. Cache it in a static field.
- It is immutable and thread-safe, so sharing one instance is safe.
- The set is fixed at creation; if the values change per call, this
  is the wrong tool.
- Measure before rewriting: for tiny inputs, simpler code may be
  just as fast and easier to read.
- Requires .NET 8 or later for `char` and `byte`; string sets need
  .NET 9 or later.

## Key Takeaways

- `SearchValues<T>` (.NET 8+) precomputes a fast search structure.
- Create once, cache in a static readonly field, reuse everywhere.
- Works with `IndexOfAny`, `ContainsAny`, and related span methods.
- Biggest gains appear with larger fixed value sets.
- Ideal for parsers, tokenizers, and protocol scanning.
