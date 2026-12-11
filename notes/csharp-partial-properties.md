# Partial Properties and Indexers in C# 13

Partial methods have existed since C# 3, but properties and indexers
could not be partial. C# 13, with .NET 9, removes that restriction,
which is especially useful for source generators that need to supply
the implementation of a property declared by hand.

## Declaring and Implementing

One part declares the property signature; another part, in the same
partial type, provides the accessors. Exactly one implementing
declaration must exist.

```csharp
public partial class Person
{
    // Declaring declaration (hand-written)
    public partial string Name { get; set; }
}

public partial class Person
{
    private string _name = "";

    // Implementing declaration (often generated)
    public partial string Name
    {
        get => _name;
        set => _name = value.Trim();
    }
}
```

The declaring part lists the accessors that exist but gives no
bodies. The implementing part must match the type, name, and accessor
set exactly.

## Why Source Generators Care

Generators for things like MVVM observable properties, serialization,
or dependency injection previously had to invent backing fields with
names the user could not predict, or force the user to write the
whole property. With partial properties, the user declares the
property and the generator fills in change notification logic.

```csharp
public partial class ViewModel
{
    // Generator supplies the body with INotifyPropertyChanged logic
    public partial int Count { get; set; }
}
```

## Partial Indexers

Indexers follow the same pattern: a declaring declaration with the
parameter list and accessor list, and one implementing declaration
with bodies.

```csharp
public partial class Grid
{
    public partial string this[int row, int col] { get; set; }
}

public partial class Grid
{
    private readonly string[,] _cells = new string[10, 10];

    public partial string this[int row, int col]
    {
        get => _cells[row, col];
        set => _cells[row, col] = value;
    }
}
```

## Rules Worth Remembering

- Both declarations must agree on accessibility and modifiers such
  as `static`, `virtual`, `override`, or `required`.
- Attributes can appear on either declaration; they are combined.
- Auto-property syntax such as `{ get; set; }` is allowed only in
  the declaring declaration, never in the implementing one.
- Unlike partial methods, a partial property cannot simply be left
  unimplemented; the implementing declaration is mandatory.

## Pitfalls and When to Use

- Use partial properties when a generator or another file genuinely
  owns the implementation; for ordinary code a normal property is
  simpler and easier to navigate.
- Splitting a property across files can confuse readers, so keep the
  declaring declaration where a reader would look first.
- Mismatched accessor sets, for example declaring `get; set;` but
  implementing only `get`, are compile errors.
- The feature needs C# 13; older language versions reject it even on
  a new runtime, so check `<LangVersion>` in shared projects.

## Key Takeaways

- C# 13 adds partial properties and partial indexers.
- One declaring declaration plus exactly one implementing declaration.
- Source generators are the main beneficiary of the feature.
- Accessors, type, and modifiers must match between both parts.
- Implementing declarations cannot use auto-property syntax.
