# Protocol Buffers Serialization in C#

Protocol Buffers (protobuf) is Google's binary serialization format. You describe your data in a `.proto` schema file, generate C# classes from it, and serialize objects to a compact binary form. It is the default wire format for gRPC, but it is equally useful for message queues and storage where payload size and speed matter.

## Schema First

The schema assigns each field a permanent number. Those numbers, not the field names, are what appear on the wire, which is why they must never be reused after a field is removed:

```proto
syntax = "proto3";

message OrderPlaced {
  string order_id = 1;
  string customer_id = 2;
  double total = 3;
  repeated OrderLine lines = 4;
}

message OrderLine {
  string sku = 1;
  int32 quantity = 2;
  double unit_price = 3;
}
```

In a .NET project, adding the `.proto` file with the `Grpc.Tools` package generates the C# types at build time. Serializing and deserializing is then a few lines:

```csharp
using Google.Protobuf;

var order = new OrderPlaced
{
    OrderId = "ord-1042",
    CustomerId = "cust-77",
    Total = 59.98,
    Lines = { new OrderLine { Sku = "KB-01", Quantity = 2, UnitPrice = 29.99 } }
};

byte[] bytes = order.ToByteArray();
OrderPlaced restored = OrderPlaced.Parser.ParseFrom(bytes);
```

## Why It Is Smaller Than JSON

JSON repeats field names in every message and encodes numbers as text. Protobuf writes a small tag byte (field number plus wire type) followed by the value, and integers use variable-length encoding: values under 128 take a single byte. For the order above, the compact JSON form is 116 bytes; the protobuf form is 48 bytes — well under half the size, and faster to parse because there is no text scanning. The exact saving depends on the data, but 2–4x smaller than JSON is typical for record-like payloads.

## Evolution Rules

Protobuf is designed for schema evolution. Adding a new field with a new number is safe: old readers ignore unknown fields, and new readers see a default value for fields old writers did not send. Removing a field is safe if you reserve its number and name so nobody reuses them. What breaks compatibility is changing a field's number or its type in an incompatible way (for example, `int32` to `string`). Treat field numbers as permanent once anything is in production.

## When to Use It — and When Not To

Protobuf shines for service-to-service traffic, high-volume events, and anywhere bandwidth or parse speed matters. It is a poor fit when humans need to read or hand-edit payloads, when you want ad-hoc querying of stored documents, or for public APIs where JSON's universality wins. Also note that protobuf has no built-in notion of required fields in proto3, so validation of "must be present" rules belongs in your application code.

## Key Takeaways

- Protobuf is schema-first binary serialization; field numbers are the wire contract.
- Payloads are typically 2–4x smaller than JSON and faster to parse.
- Adding fields is safe; reusing or renumbering fields breaks compatibility — reserve removed numbers.
- Use it for machine-to-machine traffic, not for human-edited or publicly consumed payloads.
