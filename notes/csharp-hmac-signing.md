# HMAC Signing in C#: Verifying Webhooks Safely

HMAC (Hash-based Message Authentication Code) proves two things about a
message: it was produced by someone holding a shared secret, and it was not
changed in transit. It does not encrypt anything — the payload stays readable.
That is exactly what webhook providers (Stripe, GitHub, payment gateways)
need: anyone can see the JSON body, but only the real provider can produce a
valid signature for it.

## How HMAC-SHA256 Works

HMAC mixes the secret key into the hash twice, once with an inner pad and
once with an outer pad: `HMAC(K, m) = H((K xor opad) || H((K xor ipad) || m))`.
This construction blocks length-extension attacks that break a naive
`SHA256(key + message)` scheme. The output of HMAC-SHA256 is always 32 bytes
(256 bits), which becomes 64 characters when hex-encoded.

## Signing a Payload

```csharp
using System.Security.Cryptography;
using System.Text;

static string Sign(string secret, string payload)
{
    byte[] key = Encoding.UTF8.GetBytes(secret);
    byte[] data = Encoding.UTF8.GetBytes(payload);
    using var hmac = new HMACSHA256(key);
    byte[] hash = hmac.ComputeHash(data);
    return Convert.ToHexString(hash).ToLowerInvariant();
}
```

For large payloads, use the static one-shot API or hash a stream instead of
loading everything into memory:

```csharp
byte[] mac = HMACSHA256.HashData(key, data); // .NET 6+, no instance needed
```

## Verifying a Webhook

The receiver recomputes the MAC over the **raw request body** and compares it
with the signature header. Reading the raw bytes matters: re-serializing parsed
JSON can change whitespace or key order and break a valid signature.

```csharp
app.MapPost("/webhooks/orders", async (HttpRequest request) =>
{
    using var reader = new StreamReader(request.Body);
    string rawBody = await reader.ReadToEndAsync();
    string? signature = request.Headers["X-Signature"];

    string expected = Sign(webhookSecret, rawBody);
    bool valid = signature is not null &&
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signature));

    return valid ? Results.Ok() : Results.Unauthorized();
});
```

## Why Fixed-Time Comparison Matters

A normal `==` string comparison stops at the first differing character, so an
attacker can guess a signature one character at a time by measuring response
times. `CryptographicOperations.FixedTimeEquals` always examines every byte,
so timing reveals nothing. It returns `false` immediately only when lengths
differ, which leaks nothing useful because a valid hex HMAC-SHA256 signature
is publicly known to be 64 characters.

## Worked Example: Replay Protection with Timestamps

A captured valid webhook can be resent later (a replay attack). Providers
fix this by signing `timestamp + "." + body` and rejecting old timestamps:

```csharp
string signedPayload = $"{timestamp}.{rawBody}";
string expected = Sign(webhookSecret, signedPayload);
long age = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - timestamp;
if (age > 300) return Results.Unauthorized(); // older than 5 minutes
```

With a 300-second window, a signature captured at 12:00:00 stops working at
12:05:00 even though the MAC itself is still mathematically correct.

## Common Pitfalls

- Verifying against re-serialized JSON instead of the raw body bytes.
- Comparing signatures with `==` instead of `FixedTimeEquals`.
- Using a plain hash of `secret + body` instead of a real HMAC.
- Hard-coding the secret in source instead of configuration or a secret store.
- Accepting signatures with no timestamp, allowing unlimited replays.
- Forgetting that HMAC gives authenticity, not confidentiality — still use HTTPS.

## Key Takeaways

- HMAC-SHA256 output is 32 bytes, or 64 hex characters.
- Sign and verify over the exact raw bytes that were sent.
- Always compare MACs with `CryptographicOperations.FixedTimeEquals`.
- Include a timestamp in the signed data to limit replay attacks.
- Keep the shared secret out of source control and rotate it when staff change.
