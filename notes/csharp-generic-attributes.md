# Generic Attributes in C# 11

## The Problem

Before C# 11, attributes could not be generic: `[Validator<Order>]` was a compile error, so libraries resorted to `[Validator(typeof(Order))]` and lost compile-time type checking. C# 11 allows generic attribute classes, so the type argument is checked by the compiler and available through reflection as a real `Type`.

```csharp
// Before C# 11: the type was a runtime value, easy to get wrong.
[Validator(typeof(Order))]
public sealed class OrderValidator { }

// C# 11: the type is a compile-time argument.
[Validator<Order>]
public sealed class OrderValidator { }
```

## Syntax and Rules

A generic attribute is a normal generic class deriving from `System.Attribute`:

```csharp
public sealed class ValidatorAttribute<T> : Attribute
{
    public Type ValidatedType => typeof(T);
}

public sealed class RangeAttribute<T> : Attribute where T : IComparable<T>
{
    public T Min { get; }
    public T Max { get; }
    public RangeAttribute(T min, T max) { Min = min; Max = max; }
}

[Range<int>(1, 100)]
public int Quantity { get; set; }

[Range<string>("a", "z")]
public string Code { get; set; }
```

Rules and constraints:

- The type arguments must be fully closed at the use site: `[Validator<T>]` inside a generic class is an error; `[Validator<Order>]` is fine.
- Constraints work as usual: `where T : IComparable<T>`, `where T : struct`, `where T : notnull`. A constraint violation is a compile error at the attribute use site.
- Type arguments must be valid attribute arguments in the underlying sense: they are types, so the usual attribute restrictions on values (only constants, `typeof`, enums) do not apply to the type parameter itself — but any constructor arguments still must be compile-time constants.
- The attribute class itself must be `sealed` or at least not abstract in practice; generic attributes cannot be applied with `typeof` tricks to dodge the type system.

## Worked Example: A Type-Safe Registry

A small plugin registry where each handler declares the message type it handles, with the compiler enforcing the match:

```csharp
public interface IMessage { }

public sealed record OrderPlaced(int OrderId) : IMessage;
public sealed record PaymentReceived(int OrderId, decimal Amount) : IMessage;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class HandlesAttribute<T> : Attribute where T : IMessage
{
    public Type MessageType => typeof(T);
}

[Handles<OrderPlaced>]
public sealed class OrderPlacedHandler
{
    public void Handle(OrderPlaced message) => Console.WriteLine($"Order {message.OrderId} placed.");
}

[Handles<PaymentReceived>]
public sealed class PaymentReceivedHandler
{
    public void Handle(PaymentReceived message) => Console.WriteLine($"Paid {message.Amount:C}.");
}

// Discovery: find handlers and the message type each one handles.
static Dictionary<Type, Type> DiscoverHandlers(Assembly assembly)
{
    var map = new Dictionary<Type, Type>();
    foreach (var type in assembly.GetTypes())
    {
        var attr = type.GetCustomAttribute<HandlesAttribute<IMessage>>();
        // Note: GetCustomAttribute<T> with the open generic base does not work;
        // enumerate attributes and read the generic argument instead.
        foreach (var a in type.GetCustomAttributes(inherit: false))
        {
            var attrType = a.GetType();
            if (attrType.IsGenericType &&
                attrType.GetGenericTypeDefinition() == typeof(HandlesAttribute<>))
            {
                var messageType = attrType.GetGenericArguments()[0];
                map[messageType] = type;
            }
        }
    }
    return map;
}
```

The discovery code shows the reflection reality: `HandlesAttribute<OrderPlaced>` and `HandlesAttribute<PaymentReceived>` are different closed types, so you match on the generic type definition `HandlesAttribute<>` and read the type argument with `GetGenericArguments()[0]`. For the two handlers above the map has exactly 2 entries: `OrderPlaced -> OrderPlacedHandler` and `PaymentReceived -> PaymentReceivedHandler`.

## Where Generic Attributes Shine

| Use case | Example |
|----------|---------|
| Validation | `[Validator<Order>]` instead of `[Validator(typeof(Order))]` |
| Serialization | `[JsonConverter<MyConverter>]` (already generic in System.Text.Json via `JsonConverterAttribute<T>` since .NET 7) |
| Dependency injection | `[Inject<IOrderService>]` markers resolved by the container |
| Test data | `[TestCase<T>]` style generic test fixtures in test frameworks |
| Mapping | `[MapsTo<OrderDto>]` on an entity class |

The most widely used generic attribute in practice is `JsonConverterAttribute<T>` from System.Text.Json, which arrived with .NET 7 and C# 11: `[JsonConverter(typeof(...))]` was replaced by a type-safe generic form in many codebases.

## Key Takeaways

- C# 11 allows generic attribute classes: `[Validator<Order>]` is legal, and the type argument is checked at compile time.
- Constraints work normally (`where T : IComparable<T>`), but type arguments must be fully closed at the use site.
- Through reflection, each closed attribute is a distinct type; match on `GetGenericTypeDefinition() == typeof(HandlesAttribute<>)` and read the argument with `GetGenericArguments()[0]`.
- The flagship example is `JsonConverterAttribute<T>` in System.Text.Json, which replaced the `typeof(...)` form.
- Generic attributes remove a whole class of `typeof` typos by moving the type from a runtime value to a compile-time argument.
