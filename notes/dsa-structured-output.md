# Structured Outputs and JSON Mode

Applications rarely want free-form prose from a model; they want
data — an object with named fields they can parse. Structured output
features make the model return JSON that conforms to a schema you
provide, so downstream code can deserialize it safely instead of
regex-scraping text and hoping. JSON mode is the weaker cousin: it
guarantees valid JSON syntax, but not that the fields match your
schema.

## How It Works

- **Constrained decoding**: the serving stack tracks which tokens
  can legally come next given the schema (e.g. inside a string, a
  number, or an enum value) and masks out every token that would
  break the structure. The model still chooses content, but the
  shape is enforced mechanically, token by token.
- **Schema design**: keep schemas tight — required fields, enums
  instead of free strings where the value set is known, numeric
  ranges. A loose schema gives the model room to be creative in ways
  your code did not expect.
- **Validation anyway**: even with constrained decoding, validate on
  receipt. Semantic rules ("end date after start date", "total
  equals sum of items") are not expressible in most schemas.
- **Retries**: when validation fails, send the error back and ask
  again, with a small retry cap. Each retry costs a full generation,
  so retries are a safety net, not the primary mechanism.
- **Streaming caveat**: partial JSON is not parseable until complete
  (or until a field closes), so UIs that stream must buffer or use
  incremental parsers.

## Worked Example

Suppose a model produces schema-valid output on the first try with
probability p = 0.85, and the app retries up to 3 attempts total,
with failures independent across attempts. Success within 3 attempts:

```text
P(success) = 1 − (1 − p)^3 = 1 − 0.15^3 = 1 − 0.003375 ≈ 0.9966
```

So retries lift reliability from 85% to about 99.66%. The expected
number of attempts is `1 + 0.15 + 0.15^2 = 1.1725`, i.e. about 17%
extra generation cost on average. That trade — small average cost,
large reliability gain — is why a capped retry loop is standard, and
why raising first-try validity (better schema, constrained decoding)
still matters: it cuts both failures and cost.

## Code Sketch

```csharp
async Task<Invoice> ExtractAsync(string text, int maxAttempts = 3)
{
    string? error = null;
    for (int attempt = 1; attempt <= maxAttempts; attempt++)
    {
        string json = await Model.CompleteAsync(
            prompt: BuildPrompt(text, error),   // include prior error on retry
            schema: InvoiceSchema);             // constrained decoding

        var result = InvoiceValidator.Validate(json);  // semantic checks too
        if (result.IsValid) return result.Value;
        error = result.Error;
    }
    throw new InvalidOperationException("Model could not produce valid output.");
}
```

## Key Takeaways

- Structured outputs enforce the shape during decoding; JSON mode
  only enforces syntax. Prefer schema-constrained output.
- Tight schemas (enums, required fields, ranges) prevent whole
  classes of invalid answers.
- Always validate semantics after parsing; schemas cannot express
  every rule.
- A capped retry loop that feeds the error back buys large
  reliability gains for small average cost.
