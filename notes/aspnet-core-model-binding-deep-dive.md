# ASP.NET Core Model Binding — Deep Dive

Model binding turns an incoming HTTP request — route values, query string, headers, form fields, JSON body — into the parameters of your action method. When it works you never notice it; when it fails you get a 400 with a cryptic `ModelState` error, so it pays to know exactly where each value comes from.

## Binding Sources

Each parameter is bound from one source, chosen in this order:

| Attribute | Source | Example |
|---|---|---|
| `[FromRoute]` | Route values | `/products/{id}` |
| `[FromQuery]` | Query string | `?page=2&size=20` |
| `[FromHeader]` | Request header | `X-Api-Key: abc` |
| `[FromForm]` | Form fields / multipart | HTML form posts, file uploads |
| `[FromBody]` | Request body (JSON by default) | `{"name": "Widget"}` |
| `[FromServices]` | Dependency injection | Inject a service into an action |

```csharp
[HttpGet("products/{id}")]
public IActionResult GetProduct(
    [FromRoute] int id,
    [FromQuery] bool includeReviews,
    [FromHeader(Name = "X-Api-Key")] string apiKey)
{
    ...
}
```

If no attribute is given, the framework infers the source: complex types default to `[FromBody]` in API controllers (`[ApiController]`), simple types default to route/query. In a plain MVC controller without `[ApiController]`, complex types default to form data instead — the same action can behave differently depending on the attribute, which is why being explicit is worth it.

## Complex Types and Nested Binding

A complex type's properties are bound from multiple sources at once — route values, query string, and form fields can each fill different properties:

```csharp
public class ProductFilter
{
    public string? Category { get; set; }
    public decimal? MinPrice { get; set; }
    public int Page { get; set; } = 1;
}

[HttpGet("products")]
public IActionResult Search([FromQuery] ProductFilter filter) { ... }
```

`GET /products?category=tools&minPrice=50&page=2` fills all three properties. Nested objects work with dotted keys (`address.city=Multan`), collections with indexed keys (`tags[0]=a&tags[1]=b`), and the binder is case-insensitive on property names.

Only **one** `[FromBody]` parameter is allowed per action — the request body is a single stream and can only be read once. Everything else must come from other sources.

## Custom Model Binders

When the default binder cannot build your type, implement `IModelBinder`:

```csharp
public class MoneyModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue("amount").FirstValue;
        if (decimal.TryParse(value, out var amount))
        {
            bindingContext.Result = ModelBindingResult.Success(new Money(amount, "PKR"));
            return Task.CompletedTask;
        }

        bindingContext.ModelState.AddModelError("amount", "Amount must be a number.");
        return Task.CompletedTask;
    }
}

[ModelBinder(BinderType = typeof(MoneyModelBinder))]
public record Money(decimal Amount, string Currency);
```

Register a binder globally with a `IModelBinderProvider` if the type is used across many actions, or use `[ModelBinder]` on one parameter for a one-off. Prefer a custom `JsonConverter` when the value only ever comes from JSON — a binder is for values that arrive in several shapes (query, form, route).

## Validation Integration

Binding runs first, validation second. `[ApiController]` automatically returns 400 when `ModelState` is invalid, before your action body runs:

```csharp
public class CreateProductRequest
{
    [Required, StringLength(100)]
    public string Name { get; set; } = null!;

    [Range(0.01, 100000)]
    public decimal Price { get; set; }
}
```

A `POST /products` with `{"price": -5}` returns 400 with a `ValidationProblemDetails` body listing both errors (`Name` required, `Price` out of range).

That automatic 400 is a `ValidationProblemDetails` response (see the JSON shape in the next section). You can replace it globally with `ApiBehaviorOptions.InvalidModelStateResponseFactory` if the default shape does not match your API's error contract.

## TryUpdateModelAsync

For Razor Pages and MVC actions that bind to an existing model (edit forms), `TryUpdateModelAsync` binds only the properties you whitelist, which prevents over-posting:

```csharp
public async Task<IActionResult> OnPostAsync(int id)
{
    var product = await _db.Products.FindAsync(id);
    if (product is null) return NotFound();

    // Only Name and Price can be set from the form — Id and CreatedBy cannot.
    if (await TryUpdateModelAsync(product, "", p => p.Name, p => p.Price))
    {
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }
    return Page();
}
```

Never bind a form directly onto an entity with `Bind` or a bare `[Bind]` of the whole type: a crafted request can set properties your form never showed, like `IsAdmin`.

## Binding Failures and the 400

- **Missing required value**: a non-nullable parameter with no value in the request → 400.
- **Type mismatch**: `?page=abc` for an `int` → conversion error in `ModelState` → 400 under `[ApiController]`.
- **Malformed JSON body**: `JsonException` during deserialization → 400.
- **Null body**: a `[FromBody]` parameter with an empty body and a non-nullable type → 400.

In a controller without `[ApiController]`, none of these produce an automatic 400 — the action runs with an invalid `ModelState`, and it is your code's job to check `ModelState.IsValid` and return the error.

## Key Takeaways

- Each parameter binds from one source: route, query, header, form, body, or DI — be explicit with the attribute.
- Only one `[FromBody]` per action; complex types can pull properties from several sources at once.
- `[ApiController]` turns invalid `ModelState` into an automatic 400 with `ValidationProblemDetails`.
- Custom binders (`IModelBinder`) handle types the default binder cannot build; prefer `JsonConverter` for JSON-only shapes.
- Use `TryUpdateModelAsync` with a property whitelist on edit forms to prevent over-posting.
