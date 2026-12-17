# Bounded Contexts in Domain-Driven Design

A bounded context is an explicit boundary within which a particular domain model — and the language used to describe it — is consistent. The same word can mean different things in different contexts, and that is fine, as long as each context keeps its own model instead of forcing one universal model across the whole business.

## Why One Model Fails

Consider "Customer". In Sales, a customer is a prospect with a pipeline stage and a sales rep. In Billing, a customer is a payer with a tax ID and payment terms. In Support, a customer is a requester with a ticket history and an SLA tier. A single `Customer` class containing all of these fields becomes a bloated object that every team is afraid to change, because a tweak for Billing might break Sales. Bounded contexts let each area model its own `Customer` with only the fields and rules it actually needs.

## Ubiquitous Language Inside the Boundary

Within a context, developers and domain experts share one vocabulary — the ubiquitous language — and the code uses those exact terms. If the warehouse team says "pick list" and "putaway", the Inventory context has `PickList` and `Putaway` types, not generic `Task` and `Movement` records. The boundary is what makes this precision possible: the language only has to be unambiguous inside the context, not across the entire company.

## How Contexts Communicate

Contexts integrate through explicit contracts rather than shared database tables. Common patterns include publishing domain events ("OrderPlaced") that other contexts subscribe to, calling an API, or using an anti-corruption layer that translates a foreign model into your own terms so their concepts do not leak into your code:

```csharp
// Billing context: translate Sales' event into Billing's own language.
// Billing never references Sales' Customer class directly.
public sealed class OrderPlacedHandler : INotificationHandler<OrderPlaced>
{
    private readonly IBillingAccountRepository _accounts;

    public OrderPlacedHandler(IBillingAccountRepository accounts)
        => _accounts = accounts;

    public async Task Handle(OrderPlaced notification, CancellationToken ct)
    {
        // In Billing, the buyer is a BillingAccount with payment terms,
        // not a Sales prospect with a pipeline stage.
        var account = await _accounts.GetByCustomerRefAsync(
            notification.CustomerId, ct);

        account.Charge(notification.OrderId, notification.Total);
        await _accounts.SaveAsync(account, ct);
    }
}
```

Note that only an ID and the necessary facts cross the boundary — not the other context's whole object graph.

## Contexts Are Not Necessarily Microservices

A bounded context is a modelling boundary, not a deployment unit. Several contexts can live in one deployable application as separate modules or namespaces (a modular monolith), which is often the right starting point. Splitting a context into its own service makes sense when it needs independent scaling, deployment, or team ownership — not merely because it is a separate context. Drawing the boundaries well matters more than the number of processes: a good test is whether a change in one context's rules can be made without coordinating releases with every other team.

A useful exercise when finding boundaries is to listen for where the same word changes meaning in conversation, or where different departments argue about what a status means. If "approved" means credit-checked to Finance but manager-signed-off to Operations, those are probably two contexts with two different approval concepts, not one workflow with a confusing flag.

Context mapping makes the relationships explicit. For each pair of contexts, note whether one is upstream (publishes events or an API) and the other downstream, and whether the downstream team can influence the contract or must simply adapt to it. That simple map prevents a common failure mode: a downstream context quietly depending on another team's internal tables, then breaking when those tables change.

Signs a boundary is drawn in the wrong place include:

- Every change requires coordinated edits in two contexts at once.
- The same business rule is implemented, slightly differently, in both places.
- One context constantly reaches into the other's data to finish its own work.

When those appear, the answer is usually to move the boundary — merge the contexts or redraw them around a different capability — rather than adding more integration plumbing.

## Key Takeaways

- A bounded context is where one model and one vocabulary stay consistent.
- The same term (like "Customer") legitimately means different things in different contexts.
- Integrate contexts with events and anti-corruption layers, not shared tables or shared classes.
- Contexts are modelling boundaries first; they do not have to be separate microservices.
