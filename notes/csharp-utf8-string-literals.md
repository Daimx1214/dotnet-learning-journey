# UTF-8 String Literals in C# 11

## The Problem

`ReadOnlySpan<byte>` is the workhorse of high-performance .NET: parsing, networking, and interop all run on UTF-8 bytes. Before C# 11, getting a UTF-8 span from a string literal meant `Encoding.UTF8.GetBytes("...")`, which allocates, or a hand-written `byte[]`. C# 11 adds the `u8` suffix: `"hello"u8` is a `ReadOnlySpan<byte>` containing the UTF-8 encoding of the literal, computed at compile time with zero allocation.

```csharp
ReadOnlySpan<byte> hello = "hello"u8;   // 5 bytes: 68 65 6C 6C 6F
ReadOnlySpan<byte> empty = ""u8;        // 0 bytes
```

## Byte Counts: ASCII vs Non-ASCII

The span length is the UTF-8 byte count, not the character count. ASCII characters are 1 byte each; most Latin accented characters are 2 bytes; CJK characters are 3; emoji are 4.

| Literal | Chars | UTF-8 bytes |
|---------|-------|-------------|
| `"hello"u8` | 5 | 5 |
| `"héllo"u8` | 5 | 6 (`é` = 2 bytes: 0xC3 0xA9) |
| `"€"u8` | 1 | 3 (0xE2 0x82 0xAC) |
| `"😀"u8` | 1 char, 2 UTF-16 units | 4 (0xF0 0x9F 0x98 0x80) |
| `"café"u8` | 4 | 5 |

Verify `"héllo"`: `h` (1) + `é` (2) + `l` (1) + `l` (1) + `o` (1) = 6 bytes. And `"café"`: `c` (1) + `a` (1) + `f` (1) + `é` (2) = 5 bytes. Code that assumes `span.Length == string.Length` breaks on non-ASCII input — always compare byte counts with byte counts.

## Worked Example: Parsing a Binary Header

A common use is matching known ASCII tokens in a byte stream without allocating:

```csharp
// A tiny protocol: messages start with "MSG:" followed by a payload.
static bool TryParseMessage(ReadOnlySpan<byte> input, out ReadOnlySpan<byte> payload)
{
    ReadOnlySpan<byte> prefix = "MSG:"u8; // 4 bytes
    payload = default;
    if (input.Length < prefix.Length) return false;
    if (!input[..prefix.Length].SequenceEqual(prefix)) return false;
    payload = input[prefix.Length..];
    return true;
}

// Usage:
byte[] buffer = "MSG:hello"u8.ToArray(); // 9 bytes total
bool ok = TryParseMessage(buffer, out var payload);
// ok is true; payload is "hello" (5 bytes).
```

Before `u8`, the same code needed `Encoding.UTF8.GetBytes("MSG:")` on every call or a static cached array. The literal is now embedded in the assembly as UTF-8 data and the span points directly at it.

## String Interpolation and Concatenation

`u8` literals support the same forms as normal strings, with one restriction: the result must be convertible to `ReadOnlySpan<byte>` at compile time.

```csharp
ReadOnlySpan<byte> a = "hello"u8;
ReadOnlySpan<byte> b = """
    {
        "ok": true
    }
    """u8; // raw string literal with u8 suffix

// Interpolated u8 strings are NOT allowed: $"x={value}"u8 is a compile error,
// because interpolation needs a runtime FormattableString / string.
// Build interpolated UTF-8 with Utf8String / string.Create or Encoding.UTF8.
```

Also note the type: `"hello"u8` has no implicit conversion to `byte[]` or `string`. Assign it to `ReadOnlySpan<byte>` (or `Span<byte>` via `.ToArray()`), or pass it directly to a method taking `ReadOnlySpan<byte>`.

## Interop Use

Native libraries expect null-terminated UTF-8 (`char*` / `const char*`). A `u8` literal is not null-terminated, so add the terminator explicitly when calling native code:

```csharp
// P/Invoke with a UTF-8 string: append \0 to the literal.
[LibraryImport("libc", EntryPoint = "puts")]
private static partial int Puts(byte* message);

unsafe
{
    ReadOnlySpan<byte> text = "hello\0"u8; // 6 bytes including the terminator
    fixed (byte* p = text)
    {
        Puts(p);
    }
}
```

In .NET 7+, `LibraryImport` with `StringMarshalling.Utf8` handles `string` parameters automatically; `u8` literals are for the cases where you already work in spans — parsers, `Utf8JsonWriter`, `PipeWriter`, and Kestrel internals.

## Key Takeaways

- `"text"u8` is a `ReadOnlySpan<byte>` of the literal's UTF-8 encoding, computed at compile time with zero allocation.
- Span length is the UTF-8 byte count, not the character count: `"héllo"u8` is 6 bytes, `"café"u8` is 5, `"😀"u8` is 4.
- Use `u8` literals for zero-allocation prefix matching, protocol parsing, and `Utf8JsonWriter` keys.
- Interpolated `u8` strings are not allowed; build dynamic UTF-8 with `Encoding.UTF8` or `string.Create`.
- `u8` literals are not null-terminated: append `\0` explicitly when passing the span to native code expecting a C string.
