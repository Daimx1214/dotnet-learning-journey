# Action Results in ASP.NET Core

An action result describes the HTTP response an MVC action produces:
status code, headers, and body. Returning `IActionResult` (or
`ActionResult<T>`) lets one action produce different responses for
different situations.

## Common results

| Helper | Status | Use |
|--------|--------|-----|
| `Ok(value)` | 200 | success with body |
| `CreatedAtAction(...)` | 201 | resource created, `Location` header |
| `NoContent()` | 204 | success, no body (e.g. DELETE) |
| `BadRequest(error)` | 400 | invalid input |
| `Unauthorized()` | 401 | not authenticated |
| `Forbid()` | 403 | authenticated, not allowed |
| `NotFound()` | 404 | resource does not exist |
| `Conflict()` | 409 | state conflict, e.g. duplicate |
| `UnprocessableEntity()` | 422 | semantically invalid |

## A realistic action

```csharp
[HttpPost]
public async Task<ActionResult<ProductDto>> Create(CreateProduct dto)
{
    if (await _repo.ExistsBySkuAsync(dto.Sku))
        return Conflict(new { error = "SKU already exists." });

    var product = await _repo.AddAsync(dto);
    return CreatedAtAction(
        nameof(GetById),
        new { id = product.Id },
        ProductDto.From(product));
}
```

`CreatedAtAction` builds the `Location` URL from routing, so it stays
correct if routes change.

## ActionResult<T> vs IActionResult

`ActionResult<T>` allows returning either a `T` (implicitly a 200 with
the value) or any `IActionResult`:

```csharp
[HttpGet("{id}")]
public async Task<ActionResult<ProductDto>> GetById(int id)
{
    var product = await _repo.FindAsync(id);
    return product is null ? NotFound() : ProductDto.From(product);
}
```

It also improves OpenAPI/Swagger generation because the success type
is known statically. Declare error shapes with
`[ProducesResponseType(StatusCodes.Status404NotFound)]`.

## Other result types

- `File(bytes, "application/pdf", "report.pdf")` — file download.
- `RedirectToAction("Index")` — 302 to another action.
- `Content("<b>hi</b>", "text/html")` — raw body, no formatter.
- `Json(value)` — forces JSON, bypassing content negotiation.
- `StatusCode(503, value)` — any status with a body.
- `Problem(...)` — RFC 9457 problem details, the standard error shape.

## Worked example

`POST /api/products` with a new SKU returns:

```http
HTTP/1.1 201 Created
Location: /api/products/42
Content-Type: application/json

{"id":42,"sku":"ABC-1","name":"Widget"}
```

Repeating the same POST returns `409 Conflict` with the error body,
because the SKU now exists. Same action, two different results —
exactly what `ActionResult<T>` is for.

## Pitfalls

- Returning a bare object always means 200; use results when the
  status must vary.
- `Ok(null)` sends 200 with a `null` body; prefer `NotFound()`.
- Do not mix minimal-API `Results.*` with MVC helpers in one action.
- Forgetting `[ProducesResponseType]` makes generated clients assume
  only the success response exists.

## Key Takeaways

- Action results encode status, headers, and body in one return value.
- `CreatedAtAction` gives 201 plus a routing-safe `Location` header.
- `ActionResult<T>` combines typed success with flexible errors.
- Use `Problem()` for standardised error responses.
