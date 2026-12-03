# String Comparison and Culture in C#

## The StringComparison Enum

Most string operations in .NET take a `StringComparison` value that decides how two strings are compared. The six values fall into two families: ordinal (byte-by-byte, culture-blind) and linguistic (culture-aware).

| Value | Meaning |
|-------|---------|
| `CurrentCulture` | Linguistic, using the thread's current culture |
| `CurrentCultureIgnoreCase` | Linguistic, current culture, case-insensitive |
| `InvariantCulture` | Linguistic, using the invariant culture |
| `InvariantCultureIgnoreCase` | Linguistic, invariant culture, case-insensitive |
| `Ordinal` | Byte-by-byte on UTF-16 code units |
| `OrdinalIgnoreCase` | Byte-by-byte after ASCII case folding |

The default overloads of `string.Equals`, `==`, and `string.Compare` do not all agree: `==` and `Equals(string)` are ordinal, while `string.Compare(string, string)` is culture-sensitive (`CurrentCulture`). Always pass the comparison explicitly so the behaviour is visible in the code.

## Ordinal vs Culture-Sensitive Comparison

Ordinal comparison compares UTF-16 code units one by one. It is fast, deterministic, and identical on every machine. Culture-sensitive comparison applies the linguistic rules of a culture: in most cultures `ss` and `ß` can compare equal, and accented characters sort near their base letters. That is correct for displaying sorted lists to humans, and wrong for identifiers, file paths, URLs, protocol tokens, and dictionary keys.

```csharp
string a = "strasse";
string b = "straße";

// Ordinal: different code units, so not equal.
Console.WriteLine(a.Equals(b, StringComparison.Ordinal));            // False

// Invariant culture: ß is linguistically equivalent to "ss".
Console.WriteLine(a.Equals(b, StringComparison.InvariantCulture));  // True

// Sorting differs too: ordinal sorts by code unit, culture sorts by rules.
string[] words = { "apple", "Banana", "cherry" };
Array.Sort(words, StringComparer.Ordinal);            // Banana, apple, cherry
Array.Sort(words, StringComparer.CurrentCulture);     // apple, Banana, cherry (usually)
```

## CurrentCulture vs InvariantCulture

`CurrentCulture` follows the user's locale: date formats, decimal separators, and sort order change with it. `InvariantCulture` is a fixed, English-like culture that never changes with the machine. The rule of thumb:

- **User-facing text** (display, sorting a list for a human): `CurrentCulture`.
- **Persisted or exchanged data** (file names, JSON keys, protocol values, parsing numbers from a file): `InvariantCulture` or `Ordinal`.

Parsing is where this bites hardest. `double.Parse("3.14")` succeeds under `InvariantCulture` but fails or returns `314` under a culture where `.` is a thousands separator. Always pass the culture to `Parse` and `ToString` when the value crosses a machine boundary.

## The Turkish-i Problem

Turkish has two distinct letters `i`: dotted `i` (uppercase `İ`, U+0130) and dotless `ı` (uppercase `I`). In the `tr-TR` culture, lowercasing and uppercasing follow Turkish rules, not English ones, so a case-insensitive ordinal check and a culture-sensitive check disagree.

```csharp
using System.Globalization;

var turkish = new CultureInfo("tr-TR");

// Verified behaviour: in tr-TR, "i".ToUpper() gives "İ" (U+0130),
// NOT "I". The dot is preserved because Turkish dotted-i uppercases
// to dotted capital İ.
Console.WriteLine("i".ToUpper(turkish));            // İ
Console.WriteLine("i".ToUpper(CultureInfo.InvariantCulture)); // I

// The classic bug: this is True in en-US but False in tr-TR.
Console.WriteLine("FILE".ToLower(turkish) == "file"); // False in tr-TR
Console.WriteLine("FILE".ToLower(CultureInfo.InvariantCulture) == "file"); // True
```

Work the `FILE` case out by hand: in `tr-TR`, `I` lowercases to dotless `ı`, so `"FILE".ToLower(tr-TR)` is `"fıle"`, which is not `"file"`. Code that lowercases identifiers or file extensions with the current culture breaks on a Turkish machine. Use `ToUpperInvariant()` / `ToLowerInvariant()`, or better, compare with `StringComparison.OrdinalIgnoreCase` and never change the case at all.

## StringComparer, Sorting, and Dictionary Keys

`StringComparer` provides ready-made `IEqualityComparer<string>` and `IComparer<string>` instances for each comparison mode. A dictionary's comparer is fixed at construction time, so choosing wrong there silently breaks lookups.

```csharp
// OrdinalIgnoreCase: "User" and "USER" are the same key, on every machine.
var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
byName["User"] = 1;
Console.WriteLine(byName.ContainsKey("USER")); // True

// Default dictionary: ordinal, case-sensitive.
var strict = new Dictionary<string, int>();
strict["User"] = 1;
Console.WriteLine(strict.ContainsKey("USER")); // False

// HashSet with a culture comparer is almost always a mistake:
// its equality changes when the machine's culture changes.
var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
names.Add("Daim");
Console.WriteLine(names.Contains("DAIM")); // True
```

Sorting a list for display should use `StringComparer.CurrentCulture`; sorting identifiers, keys, or anything that must be stable across machines should use `StringComparer.Ordinal` or `OrdinalIgnoreCase`.

## Key Takeaways

- `==` and `Equals(string)` are ordinal; `string.Compare` defaults to `CurrentCulture`, so always pass a `StringComparison` explicitly.
- Ordinal comparison is fast and deterministic and is the right choice for identifiers, paths, keys, and protocol values; culture-sensitive comparison is for human-facing text.
- `InvariantCulture` never changes with the machine; use it for persisted or exchanged data, and `CurrentCulture` only for display.
- The Turkish-i problem is real: in `tr-TR`, `"i".ToUpper()` gives `"İ"` (U+0130) and `"FILE".ToLower()` gives `"fıle"`, so never lowercase identifiers with the current culture.
- Pick the dictionary or set comparer at construction time; `StringComparer.OrdinalIgnoreCase` is the safe default for case-insensitive keys.
