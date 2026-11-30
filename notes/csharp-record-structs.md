# Record Structs in C#

Record structs (C# 10) bring record semantics — value-based equality, a compiler-generated `ToString`, and `with` expressions — to value types. They sit between record classes and plain structs: they are copied by value like structs, but compared by value like records. A `readonly record struct` adds immutability on top.

## Record Class vs Record Struct vs Readonly Record Struct

```csharp
// Reference type: compared by value, copied by reference.
public record Person(string Name, int Age);

// Value type: compared by value, copied by value.
public record struct Point(int X, int Y);

// Value type, immutable: fields are init-only / readonly.
public readonly record struct Coordinate(double Latitude, double Longitude);
```

The difference is visible in assignment. Copying a `Person` copies a reference (both variables see the same object); copying a `Point` copies the whole value (changing one does not affect the other). Equality, however, is value-based in all three: two `Point(1, 2)` values are equal even though they are different copies.

## Value Equality and With Expressions

```csharp
var a = new Point(1, 2);
var b = new Point(1, 2);

Console.WriteLine(a == b);          // True — value equality
Console.WriteLine(a.Equals(b));     // True

// 'with' creates a modified copy; the original is untouched.
var c = a with { X = 10 };
Console.WriteLine(a);               // Point { X = 1, Y = 2 }
Console.WriteLine(c);               // Point { X = 10, Y = 2 }

// Records print their values, not their type name.
Console.WriteLine(new Person("Daim", 22)); // Person { Name = Daim, Age = 22 }
```

`with` works on record structs exactly as on record classes, and the generated `ToString` prints every property — handy for logging and debugging. Note that a non-readonly record struct is still mutable through its properties, so `with` is a copy, not a guarantee of immutability.

## Mutability: The Readonly Difference

```csharp
public record struct MutablePoint(int X, int Y);

public readonly record struct ImmutablePoint(int X, int Y);

var p = new MutablePoint(1, 2);
p.X = 5; // compiles — the struct is mutable

var q = new ImmutablePoint(1, 2);
// q.X = 5; // compile error — init-only properties
```

A plain `record struct` has settable properties (the positional parameters become `{ get; set; }`), so it can be mutated after creation — which can surprise you when a copy is modified and the original is not. `readonly record struct` makes the properties `init`-only and the struct itself readonly, so the compiler enforces immutability and avoids defensive copies when the struct is passed around.

## When to Use Which

| Type | Use when |
|---|---|
| `record` (class) | The value is large, is shared by reference, or participates in inheritance |
| `record struct` | The value is small, short-lived, and compared by value (coordinates, ranges, money) |
| `readonly record struct` | Same as above, but immutability matters — the default choice for new value types |
| Plain `struct` | You need a value type but do not want value equality or `with` (rare) |

Keep record structs small — as a rule of thumb, 16 bytes or less (two or three fields). Larger structs get expensive to copy on every assignment and method call, and at that point a record class is usually cheaper. Also remember that a record struct cannot inherit from another record (structs cannot inherit at all), though it can implement interfaces.

## Key takeaways

- Record structs are value types with record semantics: value equality, a value-printing `ToString`, and `with` expressions.
- Copying a record struct copies the whole value; copying a record class copies only a reference — but equality is value-based in both.
- A plain `record struct` is mutable; `readonly record struct` enforces immutability and avoids defensive copies — prefer it for new value types.
- Keep record structs small (roughly 16 bytes or less); use a record class for large or shared values.
- Record structs cannot inherit, but they can implement interfaces like any struct.
