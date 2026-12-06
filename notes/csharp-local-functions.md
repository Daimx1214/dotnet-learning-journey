# Local Functions in C#

A local function is a method declared *inside* another method. It can
see the enclosing method's locals and parameters, it can be recursive,
and — unlike a lambda assigned to a `Func<>` — it is a real method,
so the compiler can optimize it like any other method.

## The Basics

```csharp
int Factorial(int n)
{
    // Local function: recursion without a named method on the class.
    int Fact(int k) => k <= 1 ? 1 : k * Fact(k - 1);
    return Fact(n);
}
```

Local functions are the natural home for small helpers that only one
method needs: validation, a recursive core, or a repeated calculation.
They keep the helper next to its only caller instead of polluting the
class with a private method nobody else uses.

## Capturing Locals — and the Cost of It

A local function can read and write the enclosing method's variables.
That capture is convenient, but it has a cost: the compiler turns
captured variables into fields of a hidden class, and the function
becomes an instance method on that class.

```csharp
void ProcessOrders(List<Order> orders)
{
    decimal total = 0;
    int processed = 0;

    // Captures total and processed: allocates a closure object.
    void Add(Order order)
    {
        total += order.Amount;
        processed++;
    }

    foreach (var order in orders) Add(order);
    Console.WriteLine($"Processed {processed} orders, total {total:C}");
}
```

**Static local functions** (C# 8) cannot capture anything, so they
never allocate a closure. Mark a local function `static` whenever it
does not need the enclosing state — the compiler enforces it, and the
function stays a plain static method.

```csharp
int SumOfSquares(int[] values)
{
    // Static: no capture, no closure allocation.
    static int Square(int x) => x * x;

    int total = 0;
    foreach (int v in values) total += Square(v);
    return total;
}
```

## Local Functions vs Lambdas

| | Local function | Lambda (`Func<>`) |
| --- | --- | --- |
| Declaration | `int F(int x) => ...;` | `Func<int, int> f = x => ...;` |
| Recursion | Yes, directly by name | Only via a captured variable (awkward) |
| `yield return` | Yes, an iterator local function | No |
| Overloads | Yes | No |
| Allocation | None if `static` | A delegate object (plus closure if it captures) |

The iterator case is the one lambdas simply cannot do:

```csharp
IEnumerable<int> EvenNumbersUpTo(int max)
{
    // The validation runs immediately; the iteration is deferred.
    if (max < 0) throw new ArgumentOutOfRangeException(nameof(max));
    return Generate();

    IEnumerable<int> Generate()
    {
        for (int i = 0; i <= max; i += 2) yield return i;
    }
}
```

Without the local function, the `throw` above would be deferred until
the first `MoveNext()` — a classic iterator-block surprise. The local
function splits eager validation from lazy enumeration cleanly.

## Rules and Limits

- A local function must be declared inside a method, constructor,
  property accessor, or another local function. It cannot be a member
  of a type.
- It can be `static` or non-static, `async`, generic, and can use
  `yield`. It cannot have modifiers like `public` or `private`.
- A local function can be called before its declaration in the
  enclosing method — declaration order does not matter.
- Attributes on local functions are limited; for example, a local
  function cannot be an entry point and cannot carry most member
  attributes.

## When to Use Them

- A recursive helper that only one method needs (tree walks,
  divide-and-conquer cores).
- Splitting eager validation from a deferred iterator, as above.
- A repeated piece of logic inside a long method, where a lambda
  would allocate on every call and a private method would be
  overkill.
- Any hot-path helper where the delegate allocation of a lambda
  shows up in profiling — a `static` local function removes it.

## When Not To

- The helper is needed by more than one method — make it a private
  method on the class.
- The helper is part of the type's public surface or needs to be
  unit-tested directly — local functions cannot be tested in
  isolation.

## Key Takeaways

- Local functions are real methods inside a method: they recurse,
  support `yield`, and can be overloaded — lambdas cannot do all of
  that.
- A local function that captures enclosing variables allocates a
  closure; mark it `static` when it needs no captured state.
- Iterator local functions split eager validation from lazy
  enumeration — the argument check runs immediately, the iteration
  stays deferred.
- Prefer a local function over a lambda for hot-path helpers where
  the delegate allocation shows up, and over a private method when
  only one method needs the helper.
- Local functions cannot be unit-tested directly — make it a class
  method when it needs its own tests.
