# C# Pattern Matching Deep Dive

Pattern matching lets you test a value's shape — its type, its properties, its members — and bind parts of it to variables, all in one expression. It replaces nested `if`/`is`/`as` chains with code that reads like the rule it implements.

## Type Patterns

The `is` operator with a type pattern tests and casts in one step:

```csharp
object value = "hello";
if (value is string text)
{
    Console.WriteLine(text.ToUpper()); // HELLO — text is bound here
}
```

The variable `text` is only in scope where the test succeeded, so there is no separate cast and no null-check dance. The older `as` + null check does the same work in more lines and with a wider scope for the variable.

## Property and Relational Patterns

Patterns compose. A property pattern tests nested properties; a relational pattern tests ranges:

```csharp
record Order(decimal Total, string Status, int Items);

string Describe(Order order) => order switch
{
    { Status: "Cancelled" } => "Cancelled",
    { Total: > 1000m, Items: >= 5 } => "Large bulk order",
    { Total: > 1000m } => "Large order",
    { Total: > 100m, Status: "Paid" } => "Paid medium order",
    { Items: 0 } => "Empty order",
    _ => "Standard order",
};
```

Check the ordering: the `> 1000m, Items >= 5` arm comes before the plain `> 1000m` arm, because the compiler evaluates arms top to bottom and the first match wins. A more specific arm placed after a general one is unreachable, and the compiler warns about it. The `_` discard arm catches everything else.

## List Patterns

C# 11 list patterns match a sequence's shape, including slices:

```csharp
int[] numbers = { 1, 2, 3, 4, 5 };
string Describe(int[] xs) => xs switch
{
    [] => "Empty",
    [var only] => $"Single: {only}",
    [1, .., 5] => "Starts with 1, ends with 5",
    [.., var last] => $"Ends with {last}",
    _ => "Something else",
};

Console.WriteLine(Describe(numbers)); // Starts with 1, ends with 5
```

The `..` slice pattern matches any number of elements (including zero), so `[1, .., 5]` also matches `[1, 5]`. List patterns work on any type with an indexer and a `Count`/`Length` — arrays, `List<T>`, and `Span<T>`.

## Pattern Combinators

`and`, `or`, and `not` combine patterns, and parentheses control grouping:

```csharp
bool IsWorkday(DayOfWeek day) => day is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

string Grade(int score) => score switch
{
    < 0 or > 100 => "Invalid",
    >= 90 => "A",
    >= 80 and < 90 => "B",
    >= 70 and < 80 => "C",
    _ => "F",
};
```

`not` inverts a pattern; `or` accepts either side. Note that `and` binds tighter than `or`, so `a or b and c` means `a or (b and c)` — use parentheses when the grouping is not obvious.

## Switch Expressions and Exhaustiveness

A switch expression returns a value and the compiler checks exhaustiveness: if the arms do not cover every possible input, it is a compile error (for enums, sealed hierarchies, and bools) or a runtime `SwitchExpressionException` (for open types like `int`). The `_` arm is the escape hatch. Prefer switch expressions over switch statements when the result is a value — they are expressions, so they compose with LINQ and assignments.

## Performance Notes

Pattern matching compiles to the same IL shapes as the `if`-else code it replaces — type tests are `isinst` instructions and relational tests are comparisons — so there is no inherent penalty. Two things to watch: property patterns evaluate each property access in order, so an expensive property (a database call, a computed getter) is evaluated on every match attempt; and a long chain of type patterns on a hot path is a chain of type tests either way, so if profiling shows it, a `Dictionary<Type, ...>` dispatch or the visitor pattern may be faster. For the overwhelming majority of code, prefer the readable pattern.

## Key Takeaways

- Type patterns combine a test and a cast: `if (x is string s)` binds `s` only where the test passed.
- Property, relational, and list patterns compose into one readable rule; arms are tried top to bottom, so order specific arms first.
- `and`, `or`, and `not` combine patterns; use parentheses when precedence is not obvious.
- Switch expressions are checked for exhaustiveness at compile time for closed types — the `_` arm covers the rest.
- Pattern matching costs the same as the equivalent `if`-else chain; keep matched properties cheap, since each is evaluated per attempt.
