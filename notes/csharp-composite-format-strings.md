# CompositeFormat: Parse Once, Format Many Times

Every call to `string.Format("Hello {0}, you have {1} messages.",
name, count)` re-parses the format string: scanning for braces,
validating indices, and working out alignment and format specifiers,
before it can substitute a single argument. .NET 8 added
`System.Text.CompositeFormat` so that parsing happens once, up
front, and each formatting call reuses the parsed result.

## Basic Usage

```csharp
using System.Text;

// Parse once, typically stored in a static readonly field.
private static readonly CompositeFormat Greeting =
    CompositeFormat.Parse("Hello {0}, you have {1} new messages.");

string text = string.Format(null, Greeting, name, count);
```

`CompositeFormat.Parse` validates the string immediately — a
malformed format throws `FormatException` at parse time (often at
startup) instead of on the first unlucky request. The parsed object
also exposes `Format` (the original string) and
`MinimumArgumentCount`, which is handy for validating resource
strings when they are loaded.

## Why It Beats string.Format in Hot Paths

In a hot path — logging, per-request message building, report
generation — the same format string is used thousands of times.
`string.Format` pays the parsing cost every time and also boxes
value-type arguments into the `params object[]` array.
`CompositeFormat` removes the repeated parsing, and the
`string.Format` overloads that accept it include generic and
span-based variants that avoid the array allocation for common
argument counts. The result is less CPU and less garbage per call,
with identical output.

The trade-off is a small upfront parse and holding the parsed
object in memory, which only pays off when the format is reused.
For a one-off format string, plain interpolation or `string.Format`
is simpler and just as fast.

## Localization Resource Strings

The strongest use case is localized text. Resource strings come
from `.resx` files or a database at runtime, so they cannot be
compile-time interpolated strings, and translators supply the
`{0}`-style placeholders:

```csharp
// Loaded once per culture when resources are initialised.
CompositeFormat orderShipped = CompositeFormat.Parse(
    resourceManager.GetString("OrderShipped", culture)!);

string message = string.Format(culture, orderShipped, orderId, eta);
```

Parsing at load time means a broken translation (unbalanced brace,
wrong placeholder) fails fast during startup or culture switch,
rather than throwing inside a user request. Passing the culture as
the `IFormatProvider` keeps numbers and dates formatted for that
locale, and arguments that implement `IFormattable` receive the
provider and any format specifier from the placeholder, exactly as
with classic `string.Format`.

## When to Reach for It

| Situation | Choice |
| --- | --- |
| One-off string building | Interpolation / `string.Format` |
| Same format in a loop or hot path | `CompositeFormat` in a static field |
| Localized resource strings | `CompositeFormat` parsed at load time |
| Logging with structured properties | The logger's own template API |

## Key Takeaways

- `CompositeFormat.Parse` (.NET 8) parses a composite format string
  once so repeated `string.Format` calls skip re-parsing.
- Malformed formats throw at parse time, which suits startup-time
  validation of resource strings.
- It shines in hot paths and localization, where the same format is
  reused many times; one-off formatting gains nothing.
- Output semantics are identical to `string.Format`, including
  `IFormatProvider` handling and `IFormattable` arguments.
