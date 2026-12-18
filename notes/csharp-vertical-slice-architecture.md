# Vertical Slice Architecture

Layered architecture groups code by technical concern — all controllers together, all services together, all repositories together. Vertical slice architecture groups code by feature instead: everything needed for one use case lives in one folder, and that folder is the unit you read, change, and delete.

## One Slice = One Use Case

A slice is typically a single folder containing the endpoint, the request and response types, the handler that does the work, and its validator. Nothing about the feature lives anywhere else.

```
Features/
  Orders/
    CreateOrder/
      CreateOrderEndpoint.cs
      CreateOrderCommand.cs
      CreateOrderHandler.cs
      CreateOrderValidator.cs
    GetOrder/
      GetOrderEndpoint.cs
      GetOrderQuery.cs
      GetOrderHandler.cs
  Customers/
    ...
```

To understand "create order" you open one folder. In a layered app the same understanding means jumping between `Controllers/`, `Services/`, `Repositories/`, and `DTOs/` and mentally reassembling the feature.

## A Slice in Code

MediatR is the common dispatch mechanism, but it is optional — a plain handler class injected into a minimal API endpoint works just as well.

```csharp
public record CreateOrderCommand(int CustomerId, List<OrderLine> Lines);

public class CreateOrderValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderValidator()
    {
        RuleFor(c => c.CustomerId).GreaterThan(0);
        RuleFor(c => c.Lines).NotEmpty();
    }
}

public class CreateOrderHandler(AppDbContext db)
{
    public async Task<int> Handle(CreateOrderCommand cmd, CancellationToken ct)
    {
        var order = new Order
        {
            CustomerId = cmd.CustomerId,
            Lines = cmd.Lines,
            PlacedAt = DateTime.UtcNow
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return order.Id;
    }
}
```

Each slice owns its own data access. Two slices may query the same tables differently; that duplication is accepted on purpose, because coupling them through a shared service is exactly what the style avoids.

## Slices vs Layers

| Aspect | Layered | Vertical slice |
|---|---|---|
| Grouping | By technical role | By feature |
| Adding a feature | Touch every layer | Add one folder |
| Deleting a feature | Hunt through layers | Delete one folder |
| Shared abstraction | Encouraged | Minimised |
| Coupling risk | Everything depends on shared services | Slices stay independent |

The real win is change locality: most real-world changes are feature-shaped ("add a discount field to order creation"), not layer-shaped, so the code you need to touch sits together.

## When Slices Hurt

Slices trade one problem for another. Logic that genuinely is shared — pricing rules used by create, update, and quote — either gets duplicated across slices or extracted into a shared module, and extracting it reintroduces the coupling you were avoiding. The discipline is to extract only when the shared concept is stable and truly identical, not merely similar-looking.

Cross-cutting concerns (logging, validation, transactions) also need a home: usually a MediatR pipeline behaviour or middleware, applied uniformly so each slice does not reinvent them. And without any structure, slices can decay into a pile of inconsistent one-off handlers — conventions for naming, validation, and error handling still matter.

## Key Takeaways

- Organise by feature, not by technical layer; one folder per use case.
- A slice holds its endpoint, handler, validator, and its own data access.
- MediatR is a convenience for dispatch and pipelines, not a requirement.
- Duplicate small things freely; extract shared logic only when it is stable
  and identical, or slices quietly become layers again.
