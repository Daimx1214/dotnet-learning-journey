# Discards and Deconstruction in C#

Deconstruction unpacks a composite value into separate variables in one
statement. A discard, written `_`, is a write-only placeholder for a value
you intentionally do not need. Together they make code that deals with
tuples, `TryParse`-style APIs, and pattern matching shorter and clearer
about intent: a `_` tells the reader "this part does not matter here".

## Tuple Deconstruction

```csharp
(string name, int age, string city) = ("Daim", 20, "Multan");
Console.WriteLine($"{name}, {age}, {city}");

// Types can be inferred with var:
var (x, y) = (10, 25);

// Existing variables can be assigned too (no var):
int a = 1, b = 2;
(a, b) = (b, a);   // swap idiom: no temp variable needed
Console.WriteLine($"{a} {b}"); // 2 1
```

The swap works because the right-hand tuple is fully evaluated before any
assignment happens, so no value is overwritten early.

## Discards with _

```csharp
// Only the city matters:
var (_, _, city) = GetPerson();

// Multiple discards are allowed; each _ is separate and unreadable:
var (_, _, _) = GetPerson(); // legal, though pointless

// out parameter you do not need:
if (int.TryParse(input, out _))
    Console.WriteLine("It is a number");

// Discard in a lambda parameter list (C# 9+):
button.Click += (_, _) => Save();
```

A discard is not a variable: you cannot read it, and several `_` in one
declaration do not collide. Note the edge case — if a real variable named
`_` is in scope, `_` refers to that variable instead of being a discard,
which can cause confusing compile errors. Avoid naming variables `_`.

## Deconstruct Methods on Custom Types

Any type with a public `Deconstruct` method returning `void` with `out`
parameters can be deconstructed, including classes, structs, and records
(records generate one automatically for positional parameters).

```csharp
public readonly record struct Point(double X, double Y);

public class Size
{
    public int Width { get; init; }
    public int Height { get; init; }

    public void Deconstruct(out int width, out int height)
    {
        width = Width;
        height = Height;
    }
}

var (w, h) = new Size { Width = 1920, Height = 1080 };
var (px, _) = new Point(3.5, 7.25); // keep X, discard Y
```

Overloaded `Deconstruct` methods with different arities are allowed, letting
callers unpack either a short or a long form of the same object.

## Discards in Pattern Matching

```csharp
object value = 42;

string Describe(object o) => o switch
{
    int n when n > 0 => $"positive int {n}",
    int _            => "zero or negative int",
    string _         => "some string",
    _                => "anything else"   // discard pattern = default
};

// Property pattern, ignoring the rest of the object:
if (person is { Age: >= 18, City: var c })
    Console.WriteLine($"Adult in {c}");
```

The standalone `_` pattern matches anything and binds nothing — it is the
idiomatic default arm of a switch expression.

## Key Takeaways

- Deconstruction unpacks tuples and any type with a `Deconstruct` method
  into variables in one statement.
- `_` is a discard: a placeholder for values you deliberately ignore, usable
  in deconstruction, `out` arguments, lambdas, and patterns.
- The swap idiom `(a, b) = (b, a)` works because the right side evaluates
  fully before assignment.
- Discards communicate intent better than unused named variables and avoid
  "variable assigned but never used" warnings.
- Never name a real variable `_`; it shadows the discard meaning.
