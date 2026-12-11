# C# `params` Collections

C# 13, shipped with .NET 9, generalizes the `params` modifier. Before
C# 13, a `params` parameter had to be an array type. Now it can be
`ReadOnlySpan<T>`, `Span<T>`, or any collection type that satisfies the
collection-expression rules, such as `List<T>`, `IEnumerable<T>`,
`IReadOnlyCollection<T>`, or `HashSet<T>`.

## The Old Array-Only Form

Traditionally, variable arguments always allocated an array at the
call site, even when the callee only read the values once.

```csharp
static int SumOld(params int[] values)
{
    var total = 0;
    foreach (var value in values)
        total += value;
    return total;
}

Console.WriteLine(SumOld(1, 2, 3)); // 6
```

That allocation is small, but in a hot path called millions of times
it creates garbage the collector must clean up.

## `params ReadOnlySpan<T>` for Zero Allocation

The most valuable new form is `params ReadOnlySpan<T>`. The compiler
can place the arguments in stack memory instead of allocating an
array, so the call can be allocation-free.

```csharp
static int Sum(params ReadOnlySpan<int> values)
{
    var total = 0;
    foreach (var value in values)
        total += value;
    return total;
}

Console.WriteLine(Sum(1, 2, 3, 4)); // 10
Console.WriteLine(Sum());           // 0
```

Callers can also pass an existing array or span directly, because a
span is a normal parameter type in its "normal form".

```csharp
int[] numbers = [10, 20, 30];
Console.WriteLine(Sum(numbers));       // array converts to span
Console.WriteLine(Sum(numbers.AsSpan(1))); // slice: 50
```

## Other Collection Types

Any type usable in a collection expression can be a `params`
parameter, which lets an API receive exactly the shape it needs.

```csharp
static void PrintTags(params IEnumerable<string> tags)
{
    foreach (var tag in tags)
        Console.WriteLine($"#{tag}");
}

static void Register(params HashSet<string> names)
{
    Console.WriteLine($"{names.Count} unique names");
}

PrintTags("csharp", "dotnet");
Register("Ali", "Sara", "Ali"); // duplicates collapse: 2
```

## Overload Resolution

When several `params` overloads exist, the compiler prefers a member
applicable in its normal form over one applicable only in expanded
form. Among expanded forms, `ReadOnlySpan<T>` is preferred over an
array, which makes it safe to add a span overload beside a legacy
array overload for performance.

## Pitfalls and When to Use

- Use `params ReadOnlySpan<T>` for performance-sensitive helpers that
  only read the arguments synchronously.
- A span cannot be stored in a field, captured by a lambda, or used
  across an `await`, so async APIs still need an array or a list.
- Adding a span overload can change which method existing calls bind
  to; recompile and re-test callers after adding one.
- Prefer `IEnumerable<T>` only when laziness matters; otherwise a
  concrete collection communicates ownership more clearly.
- The parameter must still be the last parameter, and only one
  `params` parameter is allowed.

## Key Takeaways

- C# 13 lifts the array-only restriction on `params`.
- `params ReadOnlySpan<T>` can avoid the call-site array allocation.
- `List<T>`, `HashSet<T>`, and interface types are also allowed.
- Normal-form calls beat expanded-form calls in overload resolution.
- Spans suit synchronous code; async APIs need a heap collection.
