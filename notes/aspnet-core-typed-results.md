# TypedResults in Minimal APIs (ASP.NET Core)

`TypedResults` is the strongly typed sibling of `Results` in minimal APIs. Where `Results.Ok(user)` returns an `IResult` that hides the shape of the response, `TypedResults.Ok(user)` returns a `Results<Ok<User>, NotFound>` union type that the compiler — and OpenAPI — can see. It was introduced in .NET 7 and is the recommended style for minimal APIs that need accurate API documentation.

## TypedResults vs Results

```csharp
app.MapGet("/users/{id}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    return user is null
        ? TypedResults.NotFound()
        : TypedResults.Ok(user);
});
```

The return type of this handler is inferred as `Results<NotFound, Ok<User>>`. Compare with the untyped version, which returns `IResult` and tells the compiler nothing about the possible outcomes. The runtime behaviour is identical — only the type information differs.

## Why It Matters for OpenAPI

```csharp
// Untyped: OpenAPI sees one vague 200 response (or guesses wrong).
app.MapGet("/users/{id}", (int id) =>
    users.FirstOrDefault(u => u.Id == id) is { } user
        ? Results.Ok(user)
        : Results.NotFound());

// Typed: OpenAPI generates 200 with the User schema AND a 404 response.
app.MapGet("/users/{id}", GetUser);

static Results<Ok<User>, NotFound> GetUser(int id) =>
    users.FirstOrDefault(u => u.Id == id) is { } user
        ? TypedResults.Ok(user)
        : TypedResults.NotFound();
```

With `TypedResults`, `AddOpenApi` / Swashbuckle can generate the exact response schemas and status codes from the code alone — no `[ProducesResponseType]` attributes needed. That is the main reason to use it: documentation that cannot drift from the implementation.

## Declaring the Return Type Explicitly

```csharp
app.MapPost("/users", async (UserDto dto, AppDbContext db) =>
{
    var user = new User { Name = dto.Name };
    db.Users.Add(user);
    await db.SaveChangesAsync();
    return TypedResults.Created($"/users/{user.Id}", user);
});
```

When the handler has multiple return paths, the compiler usually infers the `Results<T1, T2, ...>` union automatically. If inference fails (for example, with complex branching), declare it explicitly on the delegate:

```csharp
app.MapGet("/orders/{id}", GetOrder);

static Results<Ok<Order>, NotFound, BadRequest> GetOrder(int id)
{
    if (id <= 0) return TypedResults.BadRequest();
    var order = orders.FirstOrDefault(o => o.Id == id);
    return order is null ? TypedResults.NotFound() : TypedResults.Ok(order);
}
```

The union supports up to six result types (`Results<T1, ..., T6>`). Beyond that, the handler is probably doing too much — split it. You can also declare the union on a local function or method, as in the `GetUser` example above, when the compiler cannot infer it from a lambda's branches.

## When to Prefer Results / IResult Instead

`TypedResults` is not always the right call. Keep using plain `Results` (or return `IResult`) when:

- The handler has many possible outcomes (more than six) and the union becomes unreadable.
- You return a custom `IResult` implementation (e.g. a file stream or a custom HTML result) that has no `TypedResults` equivalent.
- You are in a controller, where `[ProducesResponseType]` attributes already document responses.

A practical rule: use `TypedResults` in minimal APIs with a small, fixed set of outcomes (the common 200/404, 201/400 cases); use `Results` for the messy, dynamic handlers.

## Key takeaways

- `TypedResults` returns a `Results<T1, T2, ...>` union, so the compiler and OpenAPI know every possible status code and response shape.
- Runtime behaviour is identical to `Results`; only the type information (and therefore the generated docs) improves.
- Declare the union explicitly on the delegate when the compiler cannot infer it from the branches.
- The union supports up to six result types; more than that is a sign the handler should be split.
- Prefer `TypedResults` for minimal APIs with a few fixed outcomes; keep `Results`/`IResult` for dynamic or custom results.
