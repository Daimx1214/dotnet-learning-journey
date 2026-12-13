# C# Raw String Literals

Raw string literals, introduced in C# 11, let you write text containing quotes, backslashes, and newlines without escape sequences. They are ideal for embedded JSON, SQL, XML, and regular expressions, in test fixtures and code-generation templates, where a normal string would be a maze of `\"` and `\\`.

## Basic Syntax

A raw string starts and ends with at least three double quotes. Everything between the delimiters is taken literally — no escape processing at all.

```csharp
string json = """
    {
      "name": "Daim",
      "path": "C:\\projects\\app"
    }
    """;
// The backslashes above are literal characters, not escapes.
```

Wait: because there is no escape processing, `"C:\\projects\\app"` in the source really contains two backslashes. Write exactly what you want in the result:

```csharp
string json = """
    { "path": "C:\projects\app" }
    """;
```

## Indentation Stripping

For a multi-line raw string, the whitespace before the closing delimiter is stripped from every line. This lets you indent the literal to match your code without that indentation leaking into the value.

```csharp
string sql = """
    SELECT Id, Name
    FROM Users
    WHERE IsActive = 1
    """;
// Value: "SELECT Id, Name\nFROM Users\nWHERE IsActive = 1"
```

Rules that follow from this:

- The closing `"""` must be on its own line for multi-line literals.
- Every content line must start with at least as much whitespace as the closing delimiter; otherwise it is a compile error.
- The newline after the opening `"""` and before the closing `"""` is not part of the value.

## Interpolation with Extra Dollar Signs

Prefix with `$` to interpolate, exactly like a normal interpolated string. Prefix with `$$` (or more) when the content itself contains single braces — then interpolation holes need that many braces, and single braces stay literal.

```csharp
string name = "Daim";
int age = 20;

string one = $"""Hello, {name}!""";

string json = $$"""
    {
      "name": "{{name}}",
      "age": {{age}}
    }
    """;
```

With `$$`, `{{name}}` is a hole and a lone `{` is just text, which is exactly what JSON needs. With `$$$`, holes use `{{{...}}}`.

## Embedding Quotes

If the content contains a run of quotes, open with more quotes than the longest run inside. Content with `"""` needs a four-quote delimiter:

```csharp
string quoted = """"
    She said """hello""" and left.
    """";
```

Single and double quotes never need escaping inside a three-quote literal.

## Pitfalls

- Trailing spaces on content lines are preserved; editors that trim them can silently change expected-output strings.
- Mixing tabs and spaces in the indentation prefix causes compile errors or surprising stripping; keep indentation uniform.
- A raw string is still a compile-time constant when not interpolated, so it can be used for attributes and `const` — but interpolated ones cannot.
- Raw strings do not remove the need for parameterised SQL; interpolating user input into a raw SQL literal is still SQL injection.

## Key Takeaways

- Three or more quotes delimit a literal with zero escape processing.
- Closing-delimiter indentation is stripped from every line.
- `$$` makes single braces literal and `{{...}}` the interpolation hole.
- Use more delimiter quotes than the longest quote run in the content.
- Best for JSON, SQL, regex, and templates that fight normal escaping.
