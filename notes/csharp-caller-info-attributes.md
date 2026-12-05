# Caller Info Attributes

Four attributes in `System.Runtime.CompilerServices` let a method learn
*where it was called from* — without the caller passing anything. The
compiler fills in the values at the call site: the member name, the source
file path, the line number, and even the source text of an argument. They
power the two places this matters most: logging and argument validation.

## The Four Attributes

```csharp
using System.Runtime.CompilerServices;

void Log(
    string message,
    [CallerMemberName] string member = "",
    [CallerFilePath]   string file   = "",
    [CallerLineNumber] int    line   = 0)
{
    Console.WriteLine($"{Path.GetFileName(file)}:{line} [{member}] {message}");
}

// Called like this — no arguments for member/file/line:
Log("Order saved"); // OrderService.cs:42 [SaveOrder] Order saved
```

The parameters must be optional (`= ""` / `= 0`) and the attributes only
work on parameters of the matching type: `string` for member name, file
path, and argument expression; `int` for the line number. If the caller
passes a value explicitly, the explicit value wins — the compiler only
fills in defaults.

## Logging Without Boilerplate

Every log call normally needs the caller to identify itself. Caller info
attributes move that burden to the compiler, so the call site stays clean
and the location can never drift out of date after a refactor or a move.

```csharp
public static class Logger
{
    public static void Info(
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => Console.WriteLine(
            $"{DateTime.UtcNow:HH:mm:ss} INFO {Path.GetFileName(file)}:{line} {member} - {message}");

    public static void Error(
        Exception ex,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0)
        => Console.WriteLine(
            $"{DateTime.UtcNow:HH:mm:ss} ERROR {Path.GetFileName(file)}:{line} {member} - {ex.Message}");
}
```

One caution: the file path is the path **on the machine that compiled the
code**. In production logs it is often a build-server path, so log only
`Path.GetFileName(file)` unless you genuinely need the full path.

## Argument Validation With CallerArgumentExpression

`[CallerArgumentExpression]` (available since C# 10 / .NET 6) captures the
source text of the argument as the caller wrote it. It turns a generic
"argument was invalid" error into one that names the exact expression.

```csharp
using System.Runtime.CompilerServices;

public static class Guard
{
    public static void Positive(
        int value,
        [CallerArgumentExpression(nameof(value))] string expression = "")
    {
        if (value <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(value), value, $"Expected {expression} to be positive, got {value}.");
    }

    public static void NotNull(
        object? value,
        [CallerArgumentExpression(nameof(value))] string expression = "")
    {
        ArgumentNullException.ThrowIfNull(value, expression);
    }
}

// Call sites stay tiny:
Guard.Positive(quantity);   // throws: Expected quantity to be positive, got -3.
Guard.NotNull(customer);    // throws ArgumentNullException naming "customer"
```

`ArgumentNullException.ThrowIfNull` already has a `paramName` parameter,
but passing the expression through keeps the *expression* (`order.Items`
rather than just `value`) in the message, which is what you actually want
when debugging. Note that `CallerArgumentExpression` takes the parameter
name as its argument — `nameof(value)` — and captures whatever expression
was passed *for that parameter*.

## How It Works (and What It Costs)

These are pure compile-time features. The compiler rewrites the call site,
injecting string/int literals as extra arguments — there is no reflection,
no stack walking, and no runtime cost beyond passing a constant. That is
also why they only work on **optional parameters**: the compiler can only
fill in arguments the caller omitted.

A few rules worth knowing:

- The attributes are ignored on parameters that are not optional, and on
  anything except method/constructor parameters (they do nothing on
  properties or fields).
- `[CallerMemberName]` inside a constructor reports `.ctor`; inside a
  property getter it reports the property name.
- Async methods report the async method's name, not the state machine's —
  the compiler handles that correctly.
- The values are baked in at compile time, so a library compiled against
  an older source layout still reports the *caller's* compile-time
  location, not the library's.

## Worked Example: A Guard That Names the Failing Expression

Given this validation helper and call site:

```csharp
Guard.Positive(order.Quantity);   // order.Quantity is -3 at runtime
```

the thrown exception message is:

```
Expected order.Quantity to be positive, got -3.
```

Compare with the same check written without caller info:

```csharp
if (order.Quantity <= 0)
    throw new ArgumentOutOfRangeException(nameof(order.Quantity));
```

which produces only `Quantity` (or, with `nameof(value)` inside a helper,
just `value`) and no trace of the value `-3`. The caller-info version
carries three facts in one message — the expression as written
(`order.Quantity`), the rule (positive), and the offending value (`-3`) —
and the call site is a single short line instead of three.

## Key Takeaways

- `CallerMemberName`, `CallerFilePath`, and `CallerLineNumber` are filled
  in by the compiler at the call site — zero runtime cost, no reflection.
- They only work on optional parameters; an explicitly passed value
  overrides the compiler-supplied one.
- They are the standard way to build loggers that always know where a
  message came from, without boilerplate at every call site.
- `CallerArgumentExpression` captures the argument's source text, so
  guard clauses can report `order.Quantity` instead of a bare `value`.
- Log only the file *name* from `CallerFilePath` — the full path is a
  build-machine path in production.
- Inside a constructor `CallerMemberName` reports `.ctor`; in async
  methods it correctly reports the async method's name.
