# ETags and Conditional Requests in ASP.NET Core

An ETag is an opaque version identifier a server attaches to a response.
On the next request the client sends it back in `If-None-Match`; if the
resource has not changed, the server replies `304 Not Modified` with no body,
saving bandwidth and rendering time. The same mechanism also powers
optimistic concurrency: `If-Match` on an update means "only apply this if the
version I read is still current."

## Strong vs Weak ETags

- A **strong** ETag (`"v42"`) guarantees byte-for-byte identity. It changes
  if any byte of the representation changes, and it can be used for range
  requests and `If-Match` concurrency checks.
- A **weak** ETag (`W/"v42"`) only claims semantic equivalence — the content
  means the same thing even if bytes differ (for example, regenerated HTML
  with a different timestamp comment). Weak ETags must not be used where
  byte identity matters.

ETag values are always quoted strings; the `W/` prefix marks weakness.

## Returning an ETag and Handling If-None-Match

```csharp
app.MapGet("/products/{id:int}", async (int id, HttpContext ctx, AppDb db) =>
{
    Product? product = await db.Products.FindAsync(id);
    if (product is null) return Results.NotFound();

    string etag = $"\"{product.RowVersion:x}\"";
    ctx.Response.Headers.ETag = etag;

    if (ctx.Request.Headers.IfNoneMatch == etag)
        return Results.StatusCode(StatusCodes.Status304NotModified);

    return Results.Ok(product);
});
```

The flow: first request returns `200` with `ETag: "2a"` and the body. The
client (browser or API consumer) caches both. The next request carries
`If-None-Match: "2a"`; if the row version is unchanged the server answers
`304` with headers only, and the client reuses its cached body.

## Worked Example: Bandwidth Saved

A product JSON payload of 2,000 bytes requested 10,000 times a day costs
20,000,000 bytes ≈ 19 MiB daily when always sent in full. If the product
changes once a day, conditional requests turn 9,999 of those responses into
header-only 304s of roughly 200 bytes: about 2,000 + 9,999 × 200 ≈ 2.0 MB,
a saving of roughly 90% — and clients also skip re-parsing the body.

## Generating ETags

- **From a row version / updated timestamp:** cheapest and stable, as above.
  SQL Server `rowversion` columns or a `LastModifiedUtc` field work well.
- **From a content hash:** hash the serialized body (for example SHA-256,
  base64-encoded). Correct for any content but you pay serialization before
  you can answer 304, so it saves bandwidth, not CPU.
- ASP.NET Core's response caching middleware and `ResponseCache` attribute
  handle `Cache-Control`, but ETag generation for APIs is usually manual or
  via a small middleware that hashes the response body.

Pair ETags with `Cache-Control: private, max-age=0, must-revalidate` when you
want clients to always revalidate but still benefit from 304s.

## Common Pitfalls

- Returning 304 for a `POST`/`PUT`; conditional `If-None-Match` 304 applies
  to `GET`/`HEAD`. For unsafe methods a failed precondition is `412`.
- Forgetting the quotes around the ETag value, which makes it invalid.
- Using a weak ETag for `If-Match` optimistic concurrency; it must be strong.
- Including per-request data (timestamps, request IDs) in the body while
  expecting the ETag to stay stable.
- Sending a body with a 304 response; it must be empty.

## Key Takeaways

- ETag + `If-None-Match` lets clients revalidate cheaply with 304 responses.
- Strong ETags mean byte-identical; weak (`W/`) means semantically equal.
- Derive ETags from a row version when possible; hash content otherwise.
- `If-Match` with a strong ETag gives optimistic concurrency on updates.
- 304 responses carry headers only, never a body.
