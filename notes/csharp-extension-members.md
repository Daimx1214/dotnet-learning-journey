# Extension Members in C# 14

C# 14, shipped with .NET 10, generalizes extension methods into
extension members. An `extension` block can now declare properties,
operators, and static members for an existing type, not just instance
methods.

## From Extension Methods to Blocks

Classic extension methods are static methods with a `this` parameter.
The new syntax groups members for a receiver type in one block.

```csharp
public static class StringExtensions
{
    extension(string text)
    {
        public bool IsBlank => string.IsNullOrWhiteSpace(text);

        public string Shout() => text.ToUpperInvariant() + "!";
    }
}
```

Callers use them exactly like real members.

```csharp
string name = "daim";
bool blank = name.IsBlank;   // false
string loud = name.Shout();  // "DAIM!"
```

## Operators and Static Members

Extension blocks can also add operators and static members to types
you do not own, which classic extension methods could never do.

```csharp
public static class IntExtensions
{
    extension(int value)
    {
        public static int Zero => 0;

        public static int operator +(int left, string right)
            => left + int.Parse(right);
    }
}
```

Static members are accessed through the extended type name, for
example `int.Zero` once the containing namespace is imported.

## Receiver Kinds

The receiver can be a value, a reference (`ref`), or a type for
static-only extensions. Generic receivers work too, with constraints
declared on the extension block.

```csharp
public static class ListExtensions
{
    extension<T>(IReadOnlyList<T> items)
    {
        public bool IsEmpty => items.Count == 0;
        public T? FirstOrDefault() => items.Count > 0 ? items[0] : default;
    }
}
```

## Pitfalls and When to Use

- Requires C# 14; older compilers do not understand `extension` blocks.
- Extension members never override real members: if the type later
  adds a member with the same signature, the real one wins silently.
- They cannot access private members of the extended type; they are
  still just static code in a static class.
- Properties must be computed from the receiver; there is no extra
  storage, so an extension property cannot hold state per instance.
- Use them to make APIs fluent and discoverable, but avoid surprising
  operators that make code harder to reason about.

## Key Takeaways

- C# 14 extension blocks add properties, operators, and statics.
- They replace scattered `this`-parameter methods with one block.
- Real members always win over extension members.
- No private access and no per-instance storage are available.
- Best for fluent helpers on types you do not own.
