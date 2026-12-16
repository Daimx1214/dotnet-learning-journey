# The Saga Pattern: Distributed Transactions Without 2PC

Placing an order touches several services: orders, payments, inventory. A
single database transaction cannot span them, and two-phase commit is rarely
available across microservices. A saga breaks the operation into a sequence
of local transactions, each with a compensating action that undoes it. If a
step fails, the saga runs compensations for the completed steps in reverse
order, leaving the system consistent — eventually, not instantly.

## Choreography vs Orchestration

- **Choreography:** each service publishes events and reacts to others'
  events. `OrderCreated` triggers payment; `PaymentFailed` triggers order
  cancellation. No central coordinator, but the overall flow is scattered
  across services and hard to trace.
- **Orchestration:** one coordinator (the saga orchestrator) sends commands
  step by step and decides what happens on failure. The flow lives in one
  place and is easy to monitor, at the cost of a central component.

For anything beyond two or three steps, orchestration is usually easier to
debug, retry, and explain.

## Worked Example: Order, Payment, Inventory

Steps and their compensations:

```text
1. Create order (Pending)        compensate: cancel order
2. Reserve inventory             compensate: release reservation
3. Charge payment                compensate: refund payment
4. Confirm order                 (final step, no compensation)
```

An orchestrator sketch:

```csharp
public async Task PlaceOrderAsync(OrderRequest request)
{
    Guid orderId = await orders.CreatePendingAsync(request);
    try
    {
        await inventory.ReserveAsync(orderId, request.Items);
        try
        {
            await payments.ChargeAsync(orderId, request.Total);
        }
        catch
        {
            await inventory.ReleaseAsync(orderId); // undo step 2
            throw;
        }
        await orders.ConfirmAsync(orderId);
    }
    catch
    {
        await orders.CancelAsync(orderId); // undo step 1
        throw;
    }
}
```

If the card is declined at step 3, the reservation is released and the order
cancelled. The customer was never charged, stock is back, and no service
holds a lock while waiting for another — each local transaction commits
immediately.

## Compensating Transactions Are Not Rollbacks

A compensation is a new business action, not a time machine. Refunding a
payment does not erase the charge; both appear on the statement. Sending a
"your order is cancelled" email compensates for a confirmation email that
cannot be unsent. Design each step so its compensation is always possible,
and order steps so the hardest-to-compensate action (charging money) happens
as late as practical.

## Reliability Requirements

- **Idempotency:** every command and compensation may be delivered twice
  (retries, redelivered messages). Handlers must detect duplicates, usually
  with an idempotency key per saga step.
- **Durable state:** the orchestrator persists saga progress so a crash
  mid-saga resumes instead of forgetting to compensate. Libraries such as
  MassTransit sagas or a simple state table with a background sweeper do this.
- **Timeouts:** a step that never replies needs a deadline after which the
  saga compensates, rather than waiting forever.
- **Semantic locks:** mark records with states like `Pending`/`Reserved` so
  other operations know the data is mid-saga and should not act on it yet.

## Common Pitfalls

- Assuming compensation always succeeds; refunds and releases can fail too
  and need their own retries and alerting.
- Non-idempotent handlers, so a retried charge bills the customer twice.
- Reading mid-saga data as final (showing a `Pending` order as confirmed).
- Choreographing a long flow until nobody can answer "where is this order
  stuck?" without reading five services' logs.
- Using a saga where one database transaction would do; sagas add eventual
  consistency complexity that monoliths do not need.

## Key Takeaways

- A saga is local transactions plus compensations, run in reverse on failure.
- Orchestration centralizes flow; choreography distributes it via events.
- Compensations are new business actions, not true rollbacks.
- Idempotency, durable saga state, and timeouts are mandatory, not optional.
- Prefer a plain transaction whenever the work fits in one database.
