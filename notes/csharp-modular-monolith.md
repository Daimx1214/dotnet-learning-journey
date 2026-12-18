# Modular Monolith

A modular monolith is one deployable application split internally into
modules with enforced boundaries — separate assemblies or namespaces, no
reaching into another module's internals, communication only through public
contracts. You get most of the organisational benefit of microservices with
none of the network, deployment, and distributed-transaction costs.

## Modules and Boundaries

Each module owns a business capability (Orders, Billing, Inventory) and
exposes a small public API: a few interfaces and DTOs, or published events.
Everything else is `internal`.

```
src/
  Modules/
    Orders/
      Orders.Contracts/    <- public: IOrderService, OrderPlaced event
      Orders/              <- internal implementation, own DbContext
    Billing/
      Billing.Contracts/
      Billing/
  Host/                    <- composition root, wires modules together
```

The rule that makes it work: a module may reference another module's
*contracts* project, never its implementation project. The compiler then
enforces the boundary for free.

## How Modules Talk

Two styles, often combined:

- **Synchronous calls** through the contract interface, when the caller needs
  an answer now (e.g. Billing asks Orders for the order total).
- **Events**, when the caller just announces something happened and others
  react (Orders publishes `OrderPlaced`; Inventory reserves stock). In-process
  events via MediatR notifications or a simple dispatcher are enough; the
  outbox pattern can make them durable if needed.

```csharp
// Orders.Contracts — the only thing other modules may see
public record OrderPlaced(int OrderId, int CustomerId, decimal Total);

public interface IOrderQueries
{
    Task<OrderSummary?> GetSummaryAsync(int orderId, CancellationToken ct);
}
```

## Separate Data per Module

Each module gets its own database schema (or at least its own tables) and its
own `DbContext`. No foreign keys across modules, no joins across module
tables, no shared entities. Cross-module references are plain IDs. This is
the discipline people skip — and the one that decides whether the monolith
can ever be split later. Shared tables weld modules together at the data
layer even if the code looks clean.

## Enforcing the Boundaries

Good intentions decay, so enforce mechanically:

- `internal` visibility plus separate assemblies, so internals are unreachable.
- Architecture tests (e.g. NetArchTest) that fail the build if a module
  references another module's implementation namespaces.
- One composition root that registers each module through a single
  `AddOrdersModule()`-style extension method.

## The Path to Microservices

Because boundaries already exist and data is already separated, extracting a
module later is mostly mechanical: move it to its own host, swap the
in-process contract call for HTTP or messaging, give it its own database.
Most systems never need that step — a modular monolith scales vertically a
long way and keeps transactions, debugging, and deployment simple. Split only
when a module needs independent scaling, deployment cadence, or team ownership.

## Key Takeaways

- One deployable, many modules, boundaries enforced by the compiler and tests.
- Modules communicate via contract interfaces and events, never internals.
- Separate schemas and DbContexts per module; cross-module links are just IDs.
- It is the sensible default before microservices — and often the final answer.
