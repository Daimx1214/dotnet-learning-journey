# Null Object Pattern in C#

The Null Object pattern replaces `null` references with a do-nothing object that implements the same interface. Callers can invoke methods on it safely, without a single null check, because the object simply does nothing (or returns a harmless default).

## The Problem: Null Checks Everywhere

When a dependency can legitimately be absent, calling code fills up with defensive checks, and forgetting one produces a `NullReferenceException` at runtime.

```csharp
public interface INotificationService
{
    void Send(string userId, string message);
}

public class OrderService
{
    private readonly INotificationService _notifications;

    public OrderService(INotificationService? notifications)
    {
        _notifications = notifications;
    }

    public void PlaceOrder(Order order)
    {
        // Every call site needs this guard, and it is easy to forget one.
        if (_notifications != null)
        {
            _notifications.Send(order.UserId, "Your order was placed.");
        }
    }
}
```

A null check is not a design; it is a leak of a "this might not exist" concern into every consumer.

## The Pattern: A Do-Nothing Implementation

Provide an implementation of the interface whose methods do nothing. It is a real object, so the compiler and the runtime treat it like any other dependency.

```csharp
public sealed class NullNotificationService : INotificationService
{
    public static readonly NullNotificationService Instance = new();

    private NullNotificationService() { }

    public void Send(string userId, string message)
    {
        // Intentionally does nothing. No notification channel configured.
    }
}
```

The consumer now needs no null check at all:

```csharp
public class OrderService
{
    private readonly INotificationService _notifications;

    public OrderService(INotificationService notifications)
    {
        // Null is no longer a valid state for this dependency.
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
    }

    public void PlaceOrder(Order order)
    {
        _notifications.Send(order.UserId, "Your order was placed.");
    }
}
```

## Built-In Example: NullLogger<T>

The .NET logging abstractions ship a ready-made Null Object, so library authors never need to null-check a logger.

```csharp
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

public class PaymentProcessor
{
    private readonly ILogger<PaymentProcessor> _logger;

    public PaymentProcessor(ILogger<PaymentProcessor>? logger = null)
    {
        // When no logger is supplied, logging calls silently do nothing.
        _logger = logger ?? NullLogger<PaymentProcessor>.Instance;
    }

    public void Process(decimal amount)
    {
        _logger.LogInformation("Processing payment of {Amount}", amount);
    }
}
```

`NullLogger<T>.Instance` is a singleton, thread-safe, and allocation-free in practice, which is exactly how a Null Object should behave.

## A Fuller Custom Example

A Null Object can also return harmless default values, not just do nothing.

```csharp
public interface IOrderDiscountPolicy
{
    decimal ApplyDiscount(decimal subtotal);
    string Description { get; }
}

public sealed class NullDiscountPolicy : IOrderDiscountPolicy
{
    public static readonly NullDiscountPolicy Instance = new();
    private NullDiscountPolicy() { }

    public decimal ApplyDiscount(decimal subtotal) => subtotal;
    public string Description => "No discount";
}

public sealed class PercentageDiscountPolicy : IOrderDiscountPolicy
{
    private readonly decimal _percentage;
    public PercentageDiscountPolicy(decimal percentage) => _percentage = percentage;

    public decimal ApplyDiscount(decimal subtotal) => subtotal * (1 - _percentage);
    public string Description => $"{_percentage:P0} off";
}
```

Wiring it up with dependency injection keeps the "no discount" case explicit and testable:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Swap this one line to enable real discounts; nothing else changes.
builder.Services.AddSingleton<IOrderDiscountPolicy>(NullDiscountPolicy.Instance);
```

## Null Object vs Nullable References

C# nullable reference types (`INotificationService?`) make absence visible at compile time, but they still push the null check onto the caller. The Null Object removes the check entirely. Use nullable references when absence is a meaningful state the caller must react to (for example, "no user found" in a lookup). Use a Null Object when absence means "do nothing" and the caller should not care.

## Null Object vs Optional / Maybe

Functional languages use `Option<T>` / `Maybe<T>` to model absence explicitly. In C#, the closest equivalents are `T?` and result types. An `Option` forces every consumer to handle the empty case, which is good when the empty case matters, but it adds ceremony when it does not. The Null Object is the pragmatic choice when "absent" and "do nothing" are the same behaviour.

## When NOT to Use It

The pattern becomes harmful when it hides a real error:

```csharp
// Bad: a missing payment gateway silently swallows charges.
public sealed class NullPaymentGateway : IPaymentGateway
{
    public Task<PaymentResult> ChargeAsync(decimal amount) =>
        Task.FromResult(new PaymentResult(Success: true)); // Lies about success!
}
```

Do not use a Null Object when:

- Doing nothing would silently corrupt data or report false success.
- The missing dependency is a configuration mistake that should fail fast at startup.
- The caller genuinely needs to know the dependency is absent to choose a different path.

A good rule: a Null Object may do nothing, but it must never lie. Returning a neutral default is fine; fabricating a success result is not.

## Key Takeaways

- The Null Object pattern replaces `null` with a do-nothing implementation of the same interface, removing null checks from callers.
- `NullLogger<T>.Instance` from `Microsoft.Extensions.Logging.Abstractions` is the canonical built-in example.
- Make the Null Object a singleton with a private constructor so it is cheap and unambiguous.
- Use it when absence means "do nothing"; use nullable references or an Option type when absence is a state the caller must react to.
- A Null Object may do nothing, but it must never fabricate a success result or hide a configuration error.
- Fail fast at startup for required dependencies; reserve the Null Object for genuinely optional behaviour.
