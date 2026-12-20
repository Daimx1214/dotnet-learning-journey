# CultureInfo and InvariantCulture in C#

A `CultureInfo` describes the conventions of a language/region pair: decimal
separator, date order, month names, currency symbol, and sorting rules. The
same `double` value `1234.5` formats as `1,234.5` in `en-US` and `1.234,5`
in `de-DE`. Code that parses or formats without thinking about culture works
on the developer's machine and breaks on a server or a user's PC elsewhere.

## Parsing and Formatting Depend on Culture

```csharp
using System.Globalization;

double price = 1234.5;
Console.WriteLine(price.ToString("N2", new CultureInfo("en-US"))); // 1,234.50
Console.WriteLine(price.ToString("N2", new CultureInfo("de-DE"))); // 1.234,50

// Parsing is the dangerous direction:
double a = double.Parse("1.234", new CultureInfo("en-US")); // 1.234
double b = double.Parse("1.234", new CultureInfo("de-DE")); // 1234 (dot = thousands)

var date = new DateTime(2026, 12, 20);
Console.WriteLine(date.ToString("d", new CultureInfo("en-US"))); // 12/20/2026
Console.WriteLine(date.ToString("d", new CultureInfo("en-GB"))); // 20/12/2026
```

When no culture is supplied, most `Parse`/`ToString` overloads silently use
`CultureInfo.CurrentCulture` of the running thread — which comes from the OS
settings of whatever machine executes the code.

## InvariantCulture: For Storage and Protocols

`CultureInfo.InvariantCulture` is a fixed, culture-independent format based
loosely on English conventions (`.` decimal separator, `MM/dd/yyyy` dates).
It never changes between machines, so use it whenever a string will be read
back by a machine rather than a person:

- Writing CSV/JSON/XML files, log files, and database text columns
- Building URLs, HTTP headers, and protocol messages
- Parsing configuration values and command-line arguments
- Round-tripping values: `value.ToString(InvariantCulture)` then
  `Parse(..., InvariantCulture)`

```csharp
string stored = price.ToString(CultureInfo.InvariantCulture); // "1234.5"
double back = double.Parse(stored, CultureInfo.InvariantCulture);
```

Rule of thumb: **display** to the user in their culture; **store and
transmit** in invariant culture. Mixing the two is how `1.234` quietly
becomes `1234` after a server migration.

## The Turkish-i Problem

Casing is culture-sensitive too. In Turkish (`tr-TR`), lowercase `i`
uppercases to `İ` (dotted capital I) and uppercase `I` lowercases to `ı`
(dotless i). So `"title".ToUpper()` under `tr-TR` produces `TİTLE`, and a
case-insensitive comparison against `"TITLE"` fails. This famously broke
software that compared file extensions, HTTP headers, or keywords with
current-culture casing.

```csharp
// Wrong for programmatic comparisons:
if (input.ToUpper() == "TITLE") { /* fails under tr-TR */ }

// Right: ordinal comparison for identifiers/keywords
if (string.Equals(input, "TITLE", StringComparison.OrdinalIgnoreCase)) { }
```

Use `StringComparison.Ordinal` / `OrdinalIgnoreCase` for anything
machine-facing (keys, tokens, file names), and culture-aware comparisons
only for sorting text shown to humans.

## CurrentCulture vs CurrentUICulture

- `CurrentCulture` — formatting and parsing of numbers, dates, currency,
  and sort order. Set from the OS regional settings.
- `CurrentUICulture` — which language resource files (`.resx`) are loaded
  for UI strings. Set from the OS display language.

They can differ: a user may run an English UI with German number formats.
Setting one does not set the other, so localization code usually sets both.
In ASP.NET Core, request localization middleware sets them per request from
the `Accept-Language` header or route values.

## Key Takeaways

- `Parse`/`ToString` without a culture use the thread's `CurrentCulture`,
  which varies by machine — an accident waiting to happen.
- Use `InvariantCulture` for storage, files, logs, and protocols; use the
  user's culture only for display.
- Casing is cultural (Turkish-i): use ordinal comparisons for identifiers
  and keywords.
- `CurrentCulture` controls formatting; `CurrentUICulture` controls UI
  resource language. They are independent.
