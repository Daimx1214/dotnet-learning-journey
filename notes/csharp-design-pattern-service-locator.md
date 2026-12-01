# Service Locator: An Anti-Pattern in C#

The Service Locator is a pattern in which code resolves its dependencies from a global, static container at runtime — typically `Locator.Resolve<T>()` — instead of receiving them through a constructor. It looks convenient, but it hides dependencies, defeats compile-time checking, and makes code hard to test. In modern .NET it is considered an anti-pattern.

## What It Looks Like

```csharp
// A global static container that anyone can reach from anywhere.
public static class ServiceLocator
{
    private static IServiceProvider? _provider;

    public static void SetProvider(IServiceProvider provider) => _provider = provider;

    public static T Resolve<T>() where T : notnull =>
        _provider!.GetRequiredService<T>();
}

public class OrderService
{
    // No constructor parameters: nothing reveals what this class needs.
    public void PlaceOrder(Order order)
    {
        var repository = ServiceLocator.Resolve<IOrderRepository>();
        var notifier = ServiceLocator.Resolve<INotificationService>();
        var logger = ServiceLocator.Resolve<ILogger<OrderService>>();

        repository.Save(order);
        notifier.Send(order.UserId, "Order placed.");
        logger.LogInformation("Order {Id} placed", order.Id);
    }
}
```

The class compiles and its constructor is empty, yet at runtime it secretly depends on three services. Nothing in its public surface says so.

## Why It Hides Dependencies

Constructor injection makes dependencies part of the type's contract: you cannot construct an `OrderService` without supplying everything it needs, and the compiler enforces it.

```csharp
public class OrderService
{
    private readonly IOrderRepository _repository;
    private readonly INotificationService _notifier;
    private readonly ILogger<OrderService> _logger;

    // The constructor IS the dependency list. Honest and checkable.
    public OrderService(
        IOrderRepository repository,
        INotificationService notifier,
        ILogger<OrderService> logger)
    {
        _repository = repository;
        _notifier = notifier;
        _logger = logger;
    }
}
```

With a Service Locator, the dependency list is invisible. A new developer reading the constructor learns nothing, and a refactoring that removes a registration is not caught until the code path runs in production.

## Compile-Time Safety Is Lost

With constructor injection, forgetting a registration fails fast: the DI container throws when it tries to build the object graph, usually at application startup. With a Service Locator, the failure is deferred to the exact moment `Resolve<T>()` executes:

```csharp
public void ShipOrder(Order order)
{
    // Compiles fine. Throws InvalidOperationException at runtime
    // if IShippingService was never registered — possibly weeks
    // after deployment, on the first real shipment.
    var shipping = ServiceLocator.Resolve<IShippingService>();
    shipping.Ship(order);
}
```

Static analysis, IDE tooling, and the compiler cannot help you, because the dependency is a string-like runtime lookup rather than a typed constructor parameter.

## Testing Becomes Painful

A class using constructor injection is trivial to unit test: pass fakes or mocks into the constructor.

```csharp
[Fact]
public void PlaceOrder_SavesOrder()
{
    var repository = new FakeOrderRepository();
    var service = new OrderService(repository, new NullNotificationService(), NullLogger<OrderService>.Instance);

    service.PlaceOrder(new Order { Id = 1 });

    Assert.Single(repository.SavedOrders);
}
```

A class using a Service Locator forces the test to configure the global container first, and that global state leaks between tests:

```csharp
[Fact]
public void PlaceOrder_SavesOrder_WithLocator()
{
    // Every test must set up global state, and tests can interfere
    // with each other if they run in parallel or in a different order.
    ServiceLocator.SetProvider(BuildTestProvider());
    var service = new OrderService(); // What does it need? Unknowable.
    service.PlaceOrder(new Order { Id = 1 });
}
```

Global mutable state in tests is a recipe for flaky, order-dependent failures.

## Hidden Runtime Failures

Service Locator code also tends to resolve services lazily and repeatedly, which hides lifetime mistakes. Resolving a scoped service (such as a `DbContext`) from a singleton locator inside a long-lived object produces the classic "cannot access a disposed object" or cross-request data leak, and the stack trace points at the `Resolve` call rather than at the real design error.

## The One Acceptable Use

There is a narrow legitimate case: the composition root itself, and legacy interop code that the framework calls without going through DI. For example, a framework callback, a static factory, or legacy code that cannot receive constructor injection may resolve one service from the container as a bridge. Even then, keep the locator call at the boundary and pass the resolved service into proper constructor-injected classes as quickly as possible.

```csharp
// Acceptable: a legacy static entry point bridging into DI.
public static class LegacyOrderImporter
{
    public static void Import(IServiceProvider provider, string filePath)
    {
        // Resolve once at the boundary, then hand off to injected code.
        var importer = provider.GetRequiredService<IOrderImporter>();
        importer.Import(filePath);
    }
}
```

Note that even here, `IServiceProvider` is passed in as a parameter rather than reached through a global static — the dependency is visible.

## Migration Path to Dependency Injection

Moving away from a Service Locator is mechanical:

1. List every `Resolve<T>()` call inside a class.
2. Add each resolved type as a constructor parameter and store it in a field.
3. Replace each `Resolve<T>()` call with the field.
4. Delete the static locator once no class uses it.
5. Register the class in the DI container so the framework constructs it with its dependencies.

```csharp
// Before: hidden dependency inside the method body.
var repository = ServiceLocator.Resolve<IOrderRepository>();

// After: explicit constructor parameter, used directly.
public OrderService(IOrderRepository repository) => _repository = repository;
// ... later: _repository.Save(order);
```

Do this one class at a time; the codebase stays working after each step, and the compiler guides you because every constructor change surfaces its call sites.

## Key Takeaways

- The Service Locator resolves dependencies from a global static container at runtime, hiding them from the class's public surface.
- It breaks compile-time checking: a missing registration fails at runtime, on the first execution of that code path, instead of at startup.
- It makes testing hard because tests must configure shared global state, which leaks between tests and causes flaky failures.
- Constructor injection is the correct alternative: dependencies become part of the type's contract and the compiler enforces them.
- The only acceptable use is at the composition root or a legacy interop boundary, resolving once and handing the service to injected code.
- Migration is mechanical: turn each `Resolve<T>()` call into a constructor parameter, one class at a time.
