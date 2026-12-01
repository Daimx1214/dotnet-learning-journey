# Custom JSON Converters in System.Text.Json

`System.Text.Json` handles most types out of the box, but real APIs rarely match your model exactly: dates arrive as Unix epoch seconds, enums as lowercase strings, money as strings. A **custom converter** — a class deriving from `JsonConverter<T>` — teaches the serializer how to read and write a type exactly the way you need.

## JsonConverter<T>: Read and Write

A converter overrides two methods: `Read` parses a `Utf8JsonReader` into your type, and `Write` emits it with a `Utf8JsonWriter`.

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

// Converts a Unix epoch-seconds number (e.g. 1701388800) to a DateTimeOffset.
public sealed class UnixEpochDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        // Always check the token before reading a value.
        if (reader.TokenType != JsonTokenType.Number)
            throw new JsonException("Expected a Unix epoch number.");

        long seconds = reader.GetInt64();
        return DateTimeOffset.FromUnixTimeSeconds(seconds);
    }

    public override void Write(
        Utf8JsonWriter writer,
        DateTimeOffset value,
        JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value.ToUnixTimeSeconds());
    }
}
```

## Registering a Converter

Two ways, and they compose:

```csharp
public sealed class Event
{
    public string Name { get; set; } = string.Empty;

    // 1. Attribute: applies to this property (or type) everywhere it is used.
    [JsonConverter(typeof(UnixEpochDateTimeOffsetConverter))]
    public DateTimeOffset StartsAt { get; set; }
}

// 2. Options: applies to every DateTimeOffset in this serializer instance.
var options = new JsonSerializerOptions
{
    Converters = { new UnixEpochDateTimeOffsetConverter() },
    PropertyNameCaseInsensitive = true
};

string json = """{"name":"Launch","startsAt":1701388800}""";
var evt = JsonSerializer.Deserialize<Event>(json, options);
Console.WriteLine(evt.StartsAt);   // 2023-12-01 00:00:00 +00:00
```

Attribute registration wins for that member; options registration is the global fallback. Prefer options when the conversion is a project-wide convention, and the attribute when it is specific to one property.

## A Realistic Example: Nullable Epoch with Null Handling

```csharp
public sealed class NullableUnixEpochConverter : JsonConverter<DateTimeOffset?>
{
    public override DateTimeOffset? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        // Converters MUST handle null explicitly — the serializer will not do it for you.
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType != JsonTokenType.Number)
            throw new JsonException("Expected a Unix epoch number or null.");

        return DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64());
    }

    public override void Write(
        Utf8JsonWriter writer,
        DateTimeOffset? value,
        JsonSerializerOptions options)
    {
        if (value is null)
            writer.WriteNullValue();
        else
            writer.WriteNumberValue(value.Value.ToUnixTimeSeconds());
    }
}
```

## JsonConverterFactory for Generic Types

When the conversion logic is the same for many types — for example, wrapping any `T` in a `{ "value": ... }` envelope — a `JsonConverterFactory` creates the right converter per type at runtime.

```csharp
// Factory: one converter definition that adapts to any T.
public sealed class ValueEnvelopeConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.IsGenericType
        && typeToConvert.GetGenericTypeDefinition() == typeof(Envelope<>);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        Type inner = typeToConvert.GetGenericArguments()[0];
        Type converterType = typeof(EnvelopeConverter<>).MakeGenericType(inner);
        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }

    private sealed class EnvelopeConverter<T> : JsonConverter<Envelope<T>>
    {
        public override Envelope<T>? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return null;
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException("Expected an object.");

            T? value = default;
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject) break;
                if (reader.TokenType == JsonTokenType.PropertyName
                    && reader.GetString() == "value")
                {
                    reader.Read();
                    value = JsonSerializer.Deserialize<T>(ref reader, options);
                }
                else
                {
                    reader.Skip();
                }
            }
            return new Envelope<T>(value);
        }

        public override void Write(Utf8JsonWriter writer, Envelope<T> value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WritePropertyName("value");
            JsonSerializer.Serialize(writer, value.Value, options);
            writer.WriteEndObject();
        }
    }
}

public sealed record Envelope<T>(T? Value);
```

## Common Pitfalls

- **Must handle null.** A converter for `T` is called for null tokens too (unless the property type is a non-nullable value type). Check `JsonTokenType.Null` first, or deserialization of `null` throws.
- **Always check the token type** before calling `GetInt64()`, `GetString()`, and friends. Reading a number as a string (or vice versa) throws `InvalidOperationException`, not a clean `JsonException`.
- **Do not call `JsonSerializer.Deserialize<T>` on the same type inside its own converter** — that re-enters the same converter and recurses forever. Use `JsonSerializer.Deserialize<SomeOtherType>` for nested values, or read the token manually.
- **Read exactly one value.** `Read` must consume the whole value it is responsible for and leave the reader positioned just past it. Under-reading corrupts the rest of the document; over-reading skips data.
- **Converters are stateless by design.** The serializer may reuse one instance across threads — keep no mutable fields.
- **`Write` must mirror `Read`.** If `Read` accepts both a number and a string, `Write` should emit the canonical form, and round-tripping must hold: `Deserialize(Serialize(x)) == x`.

## Key Takeaways

- Derive from `JsonConverter<T>` and implement `Read` (Utf8JsonReader) and `Write` (Utf8JsonWriter) for full control over a type's JSON shape.
- Register via `JsonSerializerOptions.Converters` for project-wide conventions, or `[JsonConverter]` for one property or type.
- Always check `reader.TokenType` before reading a value, and handle `JsonTokenType.Null` explicitly.
- Use `JsonConverterFactory` when one conversion rule applies to many types, such as a generic wrapper.
- Converters must be stateless and thread-safe, consume exactly one value, and never deserialize their own type recursively.
- `Read` and `Write` must be symmetric so values round-trip without loss.
