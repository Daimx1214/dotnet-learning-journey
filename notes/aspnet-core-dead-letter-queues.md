# Dead Letter Queues in ASP.NET Core Messaging

When a message consumer keeps failing on the same message, retrying it forever blocks everything behind it. A dead letter queue (DLQ) is a separate queue where such "poison" messages are parked after a bounded number of attempts, so the main flow keeps moving and the failures can be inspected later instead of being silently dropped.

## Why Messages End Up Dead-Lettered

Typical causes are a payload that no longer matches the current schema, a downstream dependency that is permanently gone (for example, a deleted customer row), or a bug triggered by one specific input. Transient faults such as a brief network blip should be retried with backoff; a DLQ is for messages that still fail after those retries are exhausted, or that can never succeed as-is.

## How Brokers Implement It

Azure Service Bus moves a message to a built-in dead-letter sub-queue when its delivery count exceeds `MaxDeliveryCount`, and also when the message expires. RabbitMQ routes rejected or expired messages to a configured dead-letter exchange (DLX), which then forwards them to a DLQ. In both cases the original message is preserved, usually with metadata explaining why it was dead-lettered, such as the failure reason and the delivery count.

## Handling Failures in Code

With the Azure Service Bus SDK, abandoning a message makes it available for redelivery and increments its delivery count. Once you decide a message is poison, dead-letter it explicitly with a reason instead of abandoning it again:

```csharp
using Azure.Messaging.ServiceBus;

async Task HandleAsync(ProcessMessageEventArgs args)
{
    try
    {
        var order = args.Message.Body.ToObjectFromJson<OrderPlaced>();
        await ProcessOrderAsync(order, args.CancellationToken);
        await args.CompleteMessageAsync(args.Message, args.CancellationToken);
    }
    catch (JsonException ex)
    {
        // Retrying will never fix a malformed payload.
        await args.DeadLetterMessageAsync(
            args.Message,
            deadLetterReason: "InvalidPayload",
            deadLetterErrorDescription: ex.Message,
            cancellationToken: args.CancellationToken);
    }
    catch (Exception) when (args.Message.DeliveryCount >= 5)
    {
        await args.DeadLetterMessageAsync(
            args.Message,
            deadLetterReason: "MaxDeliveriesExceeded",
            cancellationToken: args.CancellationToken);
    }
}
```

Note the split: permanent errors (bad JSON, validation failures) go straight to the DLQ, while transient errors get their retries first. Dead-lettering everything on the first exception defeats the retry policy; abandoning forever creates a poison-message loop.

## Working the DLQ

A DLQ nobody looks at is just a slower way to lose data. In practice you want an alert when its depth rises above zero (or a small threshold), a tool or admin page to peek at messages with their dead-letter reasons, and a safe way to fix and resubmit them. Resubmission must be idempotent: if the original failure happened halfway through processing, replaying the message should not charge a customer twice. Including a stable message ID and checking it against a processed-messages table makes replay safe.

A concrete sizing example: with `MaxDeliveryCount = 5` and exponential backoff starting at 2 seconds (2, 4, 8, 16 seconds between attempts), a failing message occupies the consumer for roughly 30 seconds of waiting before it is parked. That is long enough to ride out a short database restart, but short enough that a genuinely broken message reaches the DLQ — and your alert — within a minute.

## Key Takeaways

- A DLQ parks poison messages after bounded retries so one bad message cannot block the queue.
- Dead-letter permanent errors immediately; retry transient errors with backoff first.
- Preserve the dead-letter reason and original payload so failures can be diagnosed.
- Monitor DLQ depth and make replay idempotent, or the DLQ becomes a data-loss bucket.
