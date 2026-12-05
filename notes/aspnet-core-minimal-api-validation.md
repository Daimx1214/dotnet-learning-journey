# Validation in Minimal APIs

Minimal APIs have no `[ApiController]` attribute and no automatic model
validation, so nothing validates your input unless you add it. The
framework gives you three layers to choose from: endpoint filters for
small inline checks, `FluentValidation` for rich rules, and `TypedResults`
plus Problem Details for consistent failure responses. Pick the layer that
matches the complexity of the endpoint.

## Endpoint Filters: Inline Checks

An endpoint filter runs before the handler and can short-circuit the
request. It is the lightest option and lives right next to the endpoint
it protects.

```csharp
var app = WebApplication.CreateBuilder(args).Build();

app.MapPost("/orders", (CreateOrderDto dto) =>
{
    var order = new Order { Product = dto.Product, Quantity = dto.Quantity };
    return TypedResults.Created($"/orders/{order.Id}", order);
})
.AddEndpointFilter(async (context, next) =>
{
    var dto = context.GetArgument<CreateOrderDto>(0);
    var errors = new Dictionary<string, string[]>();

    if (string.IsNullOrWhiteSpace(dto.Product))
        errors["product"] = ["Product is required."];
    if (dto.Quantity <= 0)
        errors["quantity"] = ["Quantity must be greater than zero."];

    if (errors.Count > 0)
        return Results.ValidationProblem(errors);

    return await next(context);
});
```

`Results.ValidationProblem` returns HTTP 400 with a
`application/problem+json` body — the standard Problem Details shape
(see below). Filters compose: add one filter for validation, another for
logging, and they run in registration order.

Filters can also be reusable classes, which keeps endpoints readable when
the same rule applies to many routes:

```csharp
public sealed class ValidationFilter<T> : IEndpointFilter where T : class
{
    private readonly IValidator<T> _validator;
    public ValidationFilter(IValidator<T> validator) => _validator = validator;

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var input = context.Arguments.OfType<T>().FirstOrDefault();
        if (input is null) return await next(context);

        var result = await _validator.ValidateAsync(input);
        if (!result.IsValid)
            return Results.ValidationProblem(result.ToDictionary());

        return await next(context);
    }
}

app.MapPost("/orders", handler).AddEndpointFilter<ValidationFilter<CreateOrderDto>>();
```

## TypedResults: Making Success and Failure Explicit

`TypedResults` returns strongly-typed results (`Results<Ok<Order>,
ValidationProblem>`) so the handler's possible responses show up in
OpenAPI and the compiler checks them.

```csharp
app.MapPost("/orders", async (CreateOrderDto dto, IValidator<CreateOrderDto> validator) =>
{
    var result = await validator.ValidateAsync(dto);
    if (!result.IsValid)
        return TypedResults.ValidationProblem(result.ToDictionary());

    var order = new Order { Product = dto.Product, Quantity = dto.Quantity };
    return TypedResults.Created($"/orders/{order.Id}", order);
});
```

The return type here is inferred as
`Results<ValidationProblem, Created<Order>>` — a client generator sees
exactly two outcomes, 400 and 201, instead of guessing. Prefer
`TypedResults` over the untyped `Results` static class in any API you
document with OpenAPI.

## FluentValidation: Rich Rules

For anything beyond null/empty/range checks, FluentValidation expresses
rules declaratively and keeps them testable in isolation.

```csharp
using FluentValidation;

public sealed class CreateOrderValidator : AbstractValidator<CreateOrderDto>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.Product)
            .NotEmpty().WithMessage("Product is required.")
            .MaximumLength(100);

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.")
            .LessThanOrEqualTo(1000);

        RuleFor(x => x.DeliveryDate)
            .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today))
            .When(x => x.DeliveryDate.HasValue)
            .WithMessage("Delivery date cannot be in the past.");
    }
}

// Registration (FluentValidation.AspNetCore or manual):
builder.Services.AddValidatorsFromAssemblyContaining<CreateOrderValidator>();
```

Validators are plain classes, so unit tests call `validator.Validate(dto)`
directly without spinning up a web server — a big advantage over
data-annotation attributes scattered across DTOs.

## What the Client Sees: Problem Details

A failed validation should return RFC 7807 Problem Details, not a bare
string or a stack trace. `Results.ValidationProblem` produces this shape:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "product": ["Product is required."],
    "quantity": ["Quantity must be greater than zero."]
  }
}
```

The `errors` dictionary keys should be the JSON property names the client
sent (`product`, not `Product`), because that is what the client can map
back to its form fields. `FluentValidation`'s `ToDictionary()` already
produces camel-cased keys when the JSON serializer uses camel case;
data-annotation validation in MVC does the same automatically.

## Worked Example: One Bad Request, End to End

Send this body to the endpoint above:

```json
{ "product": "", "quantity": 0, "deliveryDate": "2026-12-01" }
```

today is 2026-12-05, so all three rules fail:

| Field | Rule broken | Message |
|---|---|---|
| `product` | `NotEmpty` | Product is required. |
| `quantity` | `GreaterThan(0)` | Quantity must be greater than zero. |
| `deliveryDate` | not in the past | Delivery date cannot be in the past. |

Response: **400 Bad Request**, `Content-Type: application/problem+json`,
with an `errors` object containing exactly those three keys. The handler
never runs, no order is created, and the client can highlight all three
fields at once — because validation collects *every* failure instead of
throwing on the first one.

## Key Takeaways

- Minimal APIs do no validation by default — no `[ApiController]`
  magic — so every endpoint needs an explicit validation step.
- Endpoint filters are best for small inline checks; a generic
  `IEndpointFilter` plus `IValidator<T>` scales the same rule across
  many endpoints.
- `TypedResults.ValidationProblem` returns a typed 400 with an RFC 7807
  Problem Details body, and makes both outcomes visible in OpenAPI.
- FluentValidation keeps rules declarative and unit-testable without a
  web server; prefer it once rules go beyond null/empty/range.
- Return all validation failures at once, keyed by the JSON property
  name the client sent, so clients can highlight every bad field.
- Validate *before* the handler runs (filter or first lines of the
  handler) so invalid requests never touch the database.
