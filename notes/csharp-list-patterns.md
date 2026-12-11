# List Patterns in C#

List patterns, added in C# 11, match a sequence against a sequence of
patterns. They work on arrays, `List<T>`, spans, and any type with an
accessible `Length` or `Count` property and an indexer.

## Matching Exact Shapes

Each element in the pattern matches the element at that position, and
the length must match exactly unless a slice pattern is present.

```csharp
int[] numbers = [1, 2, 3];

bool isOneTwoThree = numbers is [1, 2, 3];   // true
bool startsWithOne = numbers is [1, _, _];   // true, discards
bool hasThreeItems = numbers is [_, _, _];   // true
```

Element patterns can be any pattern, including relational, type, and
property patterns, so shapes and values are checked together.

```csharp
string Describe(int[] values) => values switch
{
    [] => "empty",
    [var single] => $"one value: {single}",
    [> 0, > 0] => "two positives",
    [var first, var second] => $"pair {first}, {second}",
    _ => "many values",
};
```

## Slice Patterns with `..`

The slice pattern `..` matches zero or more elements. It can appear
at the start, in the middle, or at the end, but only once per list
pattern.

```csharp
int[] scores = [95, 88, 72, 60, 41];

bool topIs95 = scores is [95, ..];          // first element
bool endsWith41 = scores is [.., 41];       // last element
bool middle = scores is [95, .., 41];       // both ends

if (scores is [var best, .. var rest])
{
    Console.WriteLine($"Best: {best}");
    Console.WriteLine($"Rest: {string.Join(", ", rest)}");
}
```

Capturing the slice with `.. var rest` gives a new array (or the
matching span slice) containing the remaining elements.

## Nested and Combined Patterns

List patterns compose with other patterns, which makes parsing
token-like data readable without manual index checks.

```csharp
string[] command = ["git", "commit", "-m", "initial"];

string action = command switch
{
    ["git", "status"] => "show status",
    ["git", "commit", "-m", var message] => $"commit: {message}",
    ["git", ..] => "some other git command",
    _ => "unknown",
};
```

## Pitfalls and When to Use

- A list pattern checks length first; `[1, 2]` does not match a
  three-element array. Add `..` when extra elements are allowed.
- Only one `..` slice is allowed per list pattern.
- Capturing a slice allocates a new array for array and list inputs;
  in hot paths prefer matching without capture, or use spans.
- Order matters in a `switch`: put specific shapes before general
  ones like `[..]` or `_`, or the compiler warns they are unreachable.
- List patterns need an indexable type; plain `IEnumerable<T>` does
  not qualify because it has no `Count` or indexer.

## Key Takeaways

- List patterns match length and elements in one expression.
- `_` discards an element; `var` captures it.
- `..` is the slice pattern for zero or more elements, once per list.
- Element patterns can be relational, type, or property patterns.
- They shine in `switch` expressions over arrays, lists, and spans.
