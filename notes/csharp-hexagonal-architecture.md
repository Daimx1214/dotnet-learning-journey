# Hexagonal Architecture (Ports and Adapters) in C#

Hexagonal architecture organises an application around a core of business logic that knows nothing about frameworks, databases, or HTTP. The core talks to the outside world only through interfaces — ports — and everything external connects through adapters that implement or call those ports.

## The Core and Its Ports

The domain core contains entities, value objects, and use-case logic, with zero references to ASP.NET Core, EF Core, or any infrastructure library. It exposes and consumes **ports**, which are plain C# interfaces:

- **Inbound (driving) ports** — what the application offers: use-case interfaces like `IPlaceOrder` that the outside world calls.
- **Outbound (driven) ports** — what the application needs: interfaces like `IOrderRepository` or `IPaymentGateway` that the core depends on but does not implement.

```csharp
// Outbound port: defined by the core, implemented by an adapter.
public interface IOrderRepository
{
    Task SaveAsync(Order order, CancellationToken ct);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct);
}

// Inbound port: a use case the outside world can drive.
public interface IPlaceOrder
{
    Task<Guid> ExecuteAsync(PlaceOrderCommand command, CancellationToken ct);
}
```

## Adapters on Both Sides

Adapters translate between the core's ports and a specific technology:

- **Driving adapters** call inbound ports: an ASP.NET Core controller, a CLI, a message-queue consumer, or a test harness. The controller's job shrinks to parsing HTTP, calling the use case, and mapping the result to a response.
- **Driven adapters** implement outbound ports: an EF Core repository, an `HttpClient`-based payment gateway, an SMTP email sender.

Because the core depends only on interfaces, swapping a driven adapter — EF Core today, Dapper tomorrow — touches no business logic. It also makes the core trivially testable: unit tests drive inbound ports directly and stub outbound ports with fakes, no web server or database required.

```csharp
// Driven adapter: EF Core lives here, never in the core.
public class EfOrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;
    public EfOrderRepository(AppDbContext db) => _db = db;

    public async Task SaveAsync(Order order, CancellationToken ct)
    {
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);
    }
    // GetByIdAsync omitted for brevity
}
```

Dependency direction is the rule that makes it work: adapters depend on the core, the core depends on nothing. In a solution layout this usually means a `Domain`/`Application` project with no package references, plus `Infrastructure` and `Api` projects referencing it. The composition root (usually `Program.cs`) wires concrete adapters to ports via dependency injection.

## Versus Clean Architecture

The two are close relatives with the same dependency rule. Clean architecture describes concentric layers (entities, use cases, interface adapters, frameworks) and is often presented as a specific folder structure. Hexagonal architecture is simpler: just inside vs outside, ports and adapters, with no prescribed layers inside the core. In practice many codebases blend them; the shared essential idea is that business logic must not depend on frameworks or infrastructure details.

## Key Takeaways

- The domain core has no framework dependencies; it communicates only through port interfaces.
- Inbound ports are use cases the world calls; outbound ports are needs the core declares (repositories, gateways).
- Adapters (controllers, EF Core, HTTP clients) depend on the core, never the reverse.
- The payoff is testability and swappable infrastructure; clean architecture applies the same rule with more prescribed layers.
