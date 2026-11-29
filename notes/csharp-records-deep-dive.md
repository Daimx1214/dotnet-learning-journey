# C# Records Deep Dive

Records, introduced in C# 9, are reference types (or value types, with `record struct`) built for immutable data. A record's defining feature is **value equality**: two records are equal when their values are equal, not when they are the same object in memory.

## Value Equality

```csharp
public record Point(int X, int Y);

var a = new Point(3, 4);
var b = new Point(3, 4);
Console.WriteLine(a == b);          // True — value equality
Console.WriteLine(a.Equals(b));     // True
Console.WriteLine(ReferenceEquals(a, b)); // False — still two objects
```

A class with the same shape would print `False` for `a == b`, because classes compare by reference. The compiler synthesizes `Equals`, `GetHashCode`, `==`, and `!=` for records, and the hash code is computed from the same members used for equality — so records work correctly as dictionary keys and in hash sets.

## With-Expressions: Non-Destructive Mutation

Records pair with `init`-only properties and `with` expressions to make immutable updates ergonomic:

```csharp
public record User(string Name, int Age, string Email);

var user = new User("Daim", 21, "daim@example.com");
var older = user with { Age = 22 }; // new record; user is unchanged
Console.WriteLine(user.Age);  // 21
Console.WriteLine(older.Age); // 22
```

`with` copies the record and applies the listed changes. For a **positional record** (declared with a primary constructor, as above), the copy constructor copies every positional property; extra properties declared in the body are copied too.

## Record Struct vs Record Class

```csharp
public record struct PointStruct(int X, int Y);   // value type, lives on the stack
public record class PointClass(int X, int Y);     // reference type (record == record class)
```

`record struct` gives value equality on a value type — useful for small immutable values in hot paths where allocation matters. It can be `readonly record struct` for extra safety. The trade-off is the usual struct one: copying is by value, so large record structs cost more to pass around. As a rule of thumb, keep record structs small (16 bytes or so) and use record classes for anything bigger.

## Init-Only Properties and Inheritance

Properties in a record are usually `init`-only: settable during construction and in `with` expressions, frozen afterwards.

```csharp
public record Shape(string Color);
public record Circle(string Color, double Radius) : Shape(Color);
public record Rectangle(string Color, double Width, double Height) : Shape(Color);

Shape s = new Circle("red", 2.5);
Console.WriteLine(s); // Circle { Color = red, Radius = 2.5 }
```

Equality in a derived record also checks the runtime type: a `Circle` and a `Rectangle` with the same `Color` are never equal, and two `Circle`s are equal only when `Color` and `Radius` match. The synthesized `ToString()` prints the type name and all properties, which makes records excellent for logging DTOs.

## Equality Edge Cases

- **Mutable members:** if a record holds a mutable reference (a `List<T>`), equality compares the reference, not the contents. Two records with equal-looking but distinct lists are unequal. Keep record members immutable or accept reference semantics for them.
- **GetHashCode and mutation:** if a mutable property changes after the record is used as a dictionary key, the hash changes and the entry is lost. Never mutate a record that is a key — or better, never make record properties settable after construction.
- **Inheritance and `==`:** the `==` operator on records is virtual in effect: comparing a base-typed variable holding a `Circle` with one holding a `Rectangle` correctly returns false, because equality includes the runtime type.

## When Records Beat Classes

Use a record when the type is **data**: DTOs, API request/response models, event messages, configuration snapshots, and value objects like `Money` or `Address`. Use a class when the type is **behaviour**: services, entities with identity (an `Order` whose identity is its `Id`, not its field values), or anything with mutable state and lifecycle methods. The test is simple: if two instances with the same values should be interchangeable, it is a record.

## Key Takeaways

- Records give value equality: `==` compares member values, and `GetHashCode` is synthesized from the same members.
- `with` expressions create modified copies without touching the original — non-destructive mutation for immutable data.
- `record struct` is a value type with value equality; keep it small and prefer `record class` for larger data.
- Inheritance works, and equality includes the runtime type, so a `Circle` is never equal to a `Rectangle`.
- Records are for data (DTOs, events, value objects); classes are for behaviour and identity — choose by what the type means, not by syntax.
