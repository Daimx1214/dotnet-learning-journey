# TypedResults in ASP.NET Core Minimal APIs

Minimal API handlers can return `Results.Ok(...)`, but that returns the
loose `IResult` interface: the compiler does not know which responses an
endpoint can produce, OpenAPI generation has to guess, and unit tests must
inspect status codes through `HttpContext`. `TypedResults` (ASP.NET Core
7+) returns concrete result types, fixing all three.

## Results vs TypedResults

```csharp
// Loose: return type says nothing about the responses.
app.MapGet("/products/{id}", (int id) =>
    id > 0 ? Results.Ok(new Product(id)) : Results.NotFound());

// Typed: the signature IS the contract.
app.MapGet("/products/{id}", Results<Ok<Product>, NotFound> (int id) =>
    id > 0 ? TypedResults.Ok(new Product(id)) : TypedResults.NotFound());
```

`Results<Ok<Product>, NotFound>` is a union-style return type combining
several result types. Returning anything outside the declared set is a compile
error, and implicit conversions let you return each member directly.

## OpenAPI Metadata for Free

Because the possible responses are in the signature, the framework infers
response metadata automatically: `Ok<Product>` becomes `200` with the
`Product` schema, `NotFound` becomes `404`, `Created<T>` becomes `201` with
a `Location`, `ValidationProblem` becomes `400`, and so on. With plain
`Results` you must add `.Produces<T>(...)` calls by hand and keep them in
sync manually — exactly the kind of drift typed results eliminate.

```csharp
app.MapPost("/products", Results<Created<Product>, ValidationProblem>
    (ProductInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Name))
        return TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { ["Name"] = ["Required"] });
    var created = new Product(1, input.Name);
    return TypedResults.Created($"/products/{created.Id}", created);
});
```

## Unit Testing Without HttpContext

Typed results expose their data as properties, so a handler extracted into
a method can be tested directly — no test server, no mocking:

```csharp
var result = ProductEndpoints.GetById(0);
Assert.IsType<NotFound>(result.Result);

var ok = ProductEndpoints.GetById(5);
var okResult = Assert.IsType<Ok<Product>>(ok.Result);
Assert.Equal(5, okResult.Value!.Id);
```

With `IResult` you would have to execute the result against a fake
`HttpContext` and read the status code and body back out.

## Worked Example: Status Codes Line Up

For the `GetById` handler above: id 5 returns `Ok<Product>` → HTTP 200 with
JSON body; id 0 returns `NotFound` → HTTP 404 with an empty body. The
OpenAPI document lists both responses with correct schemas, and the unit
test asserts both branches — three artifacts (runtime, docs, tests) all
derived from one signature, so they cannot silently disagree.

## Pitfalls

- **Mixing the two:** `Results.Ok` inside a `Results<...>` handler will not
  convert; use `TypedResults.*` consistently in typed handlers.
- **Forgetting the namespace:** the types live in
  `Microsoft.AspNetCore.Http.HttpResults`.
- **Over-declaring:** listing results the handler never returns pollutes the
  OpenAPI doc; declare exactly what can happen.
- Typed results describe responses, not request validation — pair with
  endpoint filters or manual checks for input rules.

## Key Takeaways

- `TypedResults` + `Results<T1, T2, ...>` makes the handler signature the
  response contract, checked by the compiler.
- OpenAPI response metadata is inferred from the signature, no `.Produces`
  bookkeeping.
- Results carry inspectable properties, so handlers unit-test cleanly
  without an `HttpContext`.
