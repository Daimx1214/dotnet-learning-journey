# RabbitMQ Basics

RabbitMQ is a message broker: producers publish messages to an
**exchange**, the exchange routes them to **queues** according to
**bindings**, and consumers read from the queues. The producer never
talks to a queue directly, and the consumer never talks to the
exchange — that decoupling is the whole point. A service can publish
an event and not care who consumes it, or even whether anyone does
yet.

## The Core Pieces

- **Producer** — sends messages to an exchange.
- **Exchange** — routes messages to queues using a routing key and
  binding rules. It holds no messages itself.
- **Queue** — stores messages until a consumer takes them.
- **Binding** — the rule linking an exchange to a queue, with an
  optional pattern.
- **Consumer** — reads messages from a queue and **acknowledges**
  them when done; an unacknowledged message is redelivered.

## Exchange Types

| Exchange | Routing rule | Use for |
| --- | --- | --- |
| **Direct** | Routing key must equal the binding key exactly | One queue per message type |
| **Fanout** | Ignores the routing key; sends to *every* bound queue | Broadcasts, cache invalidation |
| **Topic** | Routing key matched against a pattern (`*` = one word, `#` = zero or more words) | Selective subscriptions |
| **Headers** | Matches on message header key-values instead of a routing key | Routing on metadata |

A **routing key** is a dot-separated string like
`orders.eu.created`. A **binding key** is the pattern a queue
registers. With a topic exchange, `*` matches exactly one word and
`#` matches zero or more words.

## Worked Routing Example

Topic exchange `shop-events`, three published messages with routing
keys:

- `orders.eu.created`
- `orders.us.shipped`
- `payments.eu.refunded`

| Binding key | Receives | Why |
| --- | --- | --- |
| `orders.#` | `orders.eu.created`, `orders.us.shipped` (2 of 3) | `#` matches any tail after `orders.`; `payments...` does not start with `orders` |
| `orders.eu.*` | `orders.eu.created` only | `*` matches exactly one word (`created`); `orders.us.shipped` fails on `us` ≠ `eu` |
| `#.eu.*` | `orders.eu.created`, `payments.eu.refunded` | `#` swallows the first word(s), then `eu`, then one word — both messages fit |

A common mistake is assuming `*` matches several words: it does
not — `orders.*` would match `orders.created` but **not**
`orders.eu.created`, because `eu.created` is two words.

## Acknowledgements and Prefetch

A consumer must **ack** a message after processing it. If the
consumer crashes before acking, RabbitMQ requeues the message and
another consumer gets it — that is the at-least-once guarantee.
Rejecting with `requeue: false` (or a message that fails too many
times) sends it to a **dead-letter exchange** instead of looping
forever.

**Prefetch (QoS)** limits how many unacknowledged messages one
consumer can hold:

```csharp
channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);
```

With `prefetchCount: 10`, a fast consumer cannot starve the others
by grabbing the whole queue, and a slow consumer is not buried under
messages it cannot process. Without a prefetch limit, RabbitMQ hands
messages out round-robin and a slow consumer still receives its full
share — which then sits unprocessed.

## Publishing and Consuming in C#

```csharp
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

var factory = new ConnectionFactory { HostName = "localhost" };
using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();

channel.ExchangeDeclare("shop-events", ExchangeType.Topic, durable: true);
channel.QueueDeclare("eu-orders", durable: true, exclusive: false, autoDelete: false);
channel.QueueBind("eu-orders", "shop-events", "orders.eu.*");

// Publish: the producer only names the exchange and a routing key.
byte[] body = Encoding.UTF8.GetBytes("Order #42 created");
channel.BasicPublish("shop-events", "orders.eu.created", basicProperties: null, body: body);

// Consume with manual ack: ack only after the work succeeds.
var consumer = new EventingBasicConsumer(channel);
consumer.Received += (_, ea) =>
{
    var message = Encoding.UTF8.GetString(ea.Body.Span);
    Process(message);                       // do the work first...
    channel.BasicAck(ea.DeliveryTag, multiple: false); // ...then ack
};
channel.BasicConsume("eu-orders", autoAck: false, consumer);
```

`durable: true` on exchanges and queues (plus persistent messages)
means they survive a broker restart; without it, everything in
memory is lost when RabbitMQ restarts.

## Key Takeaways

- Producers publish to exchanges, exchanges route to queues via
  bindings, consumers read queues — producers and consumers never
  know about each other.
- Four exchange types: direct (exact key), fanout (all queues),
  topic (pattern), headers (metadata).
- Topic patterns: `*` = exactly one word, `#` = zero or more words.
  `orders.#` catches 2 of the 3 example messages;
  `orders.eu.*` catches only `orders.eu.created`;
  `#.eu.*` catches the two `eu` messages.
- Ack after processing for at-least-once delivery; unacked messages
  are redelivered, rejected ones go to a dead-letter exchange.
- Prefetch (QoS) caps unacknowledged messages per consumer so a
  slow consumer is not buried; durable queues plus persistent
  messages survive a broker restart.
