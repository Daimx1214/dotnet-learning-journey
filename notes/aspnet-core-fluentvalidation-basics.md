# FluentValidation Basics

## The Problem

Data annotations (`[Required]`, `[StringLength]`) mix validation rules into models, cannot express cross-property rules cleanly, and are awkward to unit test. FluentValidation is a library that expresses validation as a separate, testable validator class with a fluent API: `RuleFor(x => x.Email).NotEmpty().EmailAddress()`. ASP.NET Core integrates it so invalid requests automatically produce 400 responses.

Install the packages: `FluentValidation.AspNetCore` (or `FluentValidation` plus manual integration in .NET 7+, where the automatic integration package is community-maintained).

## A First Validator

```csharp
using FluentValidation;

public sealed record CreateOrderRequest(
    string CustomerEmail,
    string? CouponCode,
    decimal Total,
    DateTime DeliveryDate,
    List<OrderLineRequest> Lines);

public sealed record OrderLineRequest(string Sku, int Quantity, decimal UnitPrice);

public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(x => x.CustomerEmail)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email must be a valid email address.");

        RuleFor(x => x.Total)
            .GreaterThan(0).WithMessage("Total must be greater than zero.");

        // Cross-property rule: coupon only valid for orders over 50.
        RuleFor(x => x.CouponCode)
            .Must((request, coupon) => coupon is null || request.Total >= 50)
            .WithMessage("Coupons require an order total of at least 50.");

        RuleFor(x => x.Lines)
            .NotEmpty().WithMessage("An order needs at least one line.");

        // Each line is validated by its own validator.
        RuleForEach(x => x.Lines).SetValidator(new OrderLineRequestValidator());
    }
}

public sealed class OrderLineRequestValidator : AbstractValidator<OrderLineRequest>
{
    public OrderLineRequestValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Quantity).InclusiveBetween(1, 999);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
    }
}
```

Note the coupon rule: `Must((request, coupon) => ...)` receives the whole request, which is how cross-property rules are written.

## ASP.NET Core Integration

Register validators from the assembly and let the framework validate on model binding:

```csharp
// Program.cs
builder.Services.AddValidatorsFromAssemblyContaining<CreateOrderRequestValidator>();
builder.Services.AddFluentValidationAutoValidation(); // .NET 7+ via FluentValidation.AspNetCore

// Minimal API endpoint: validation runs before the handler.
app.MapPost("/orders", (CreateOrderRequest request) =>
{
    // Reached only when the request is valid; otherwise a 400 is returned.
    return Results.Created($"/orders/{Guid.NewGuid()}", request);
});
```

An invalid request returns `400 Bad Request` with a `ValidationProblemDetails` body listing each property error.

## Custom Validators and Reuse

```csharp
public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        // Reusable custom rule via a Must predicate.
        RuleFor(x => x.CustomerEmail).Must(BeACompanyEmail)
            .WithMessage("Orders require a company email address.");
    }

    private static bool BeACompanyEmail(string email) =>
        email.EndsWith("@acme.com", StringComparison.OrdinalIgnoreCase);
}
```

Built-in validators worth knowing: `NotEmpty`, `Length(min, max)`, `Matches(regex)`, `EmailAddress`, `InclusiveBetween`, `Must`, `When` / `Unless` for conditional rules, and `CascadeMode.Stop` to stop after the first failure on a property.

## Testing a Validator

Validators are plain classes, so they unit test without a web host:

```csharp
[Fact]
public void Coupon_requires_total_of_50()
{
    var validator = new CreateOrderRequestValidator();
    var request = new CreateOrderRequest(
        "a@acme.com", "SAVE10", 40, // total below the 50 threshold
        DateTime.Today.AddDays(1), [new OrderLineRequest("SKU-1", 1, 40)]);

    var result = validator.Validate(request);
    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(request.CouponCode));
}
```

This test fails validation exactly on the coupon rule: total 40 is below 50 while a coupon is present, so the only error is on `CouponCode`.

## Key Takeaways

- FluentValidation moves rules out of models into separate `AbstractValidator<T>` classes that are fluent, composable and unit-testable.
- `RuleForEach(...).SetValidator(...)` validates child collections with their own validator; `Must((request, value) => ...)` expresses cross-property rules.
- Register with `AddValidatorsFromAssemblyContaining` and enable auto-validation; invalid requests return a 400 with `ValidationProblemDetails`.
- `CascadeMode.Stop` prevents a cascade of errors on one property; `When` / `Unless` make rules conditional.
- Test validators directly with `validator.Validate(request)` — no web host needed — and assert on `result.Errors` by property name.
