# Schema Registry and Avro

The schema-evolution note in this repo covers the rules for changing
message formats safely. This note covers the enforcement side: a
schema registry that stores every version of an event schema and
rejects changes that break the compatibility mode you configured,
using Avro as the format. It is the setup Kafka systems commonly use
(Confluent Schema Registry being the best-known implementation).

## Why a Registry

Avro's binary encoding contains no field names or types — just
values in schema order — so a reader cannot decode a message without
the exact schema the writer used. Embedding the full schema in every
message would waste bandwidth. Instead, producers register the
schema once, get back a small numeric id, and stamp that id on each
message. Consumers fetch the schema by id (and cache it), then use
Avro's resolution rules to read the writer's data with their own
reader schema.

## Wire Format

The Confluent wire format prefixes the Avro payload with 5 bytes:

```text
Byte 0      : magic byte, always 0x00
Bytes 1-4   : schema id, 4-byte big-endian integer
Bytes 5..   : Avro binary payload encoded with that schema
```

A consumer reads the id, looks the schema up in the registry, and
decodes. Because the id is in the message, old messages in the topic
remain readable forever, as long as their schema versions stay
registered.

## Avro Evolution Rules

Avro resolution matches fields by name between writer and reader
schemas:

- A field in the reader but not the writer must declare a
  **default** in the reader schema; the default fills in.
- A field in the writer but not the reader is simply skipped.
- Renaming a field looks like a delete plus an add, so it needs a
  default (or an alias) to survive.
- Type changes are only allowed for safe promotions, such as
  `int` to `long`; `string` to `int` is rejected.

```json
{
  "type": "record",
  "name": "OrderPlaced",
  "fields": [
    { "name": "order_id", "type": "long" },
    { "name": "currency", "type": "string", "default": "USD" }
  ]
}
```

Here `currency` was added with a default, so a new consumer can
read old messages that lack it.

## Compatibility Modes

The registry checks each new schema version against previous ones
before accepting it:

| Mode | Meaning | Allowed changes (examples) |
| --- | --- | --- |
| BACKWARD | New schema reads old data | Delete fields; add fields with defaults |
| FORWARD | Old schema reads new data | Add fields; delete fields that had defaults |
| FULL | Both directions | Only changes safe both ways |
| NONE | No checks | Anything (dangerous) |

BACKWARD is the usual default: upgrade consumers first, then let
producers emit the new shape. Transitive variants (for example
BACKWARD_TRANSITIVE) check against all previous versions, not just
the latest, which matters when consumers may be several versions
behind. A rejected registration fails the producer's deploy or
startup, turning a silent data-corruption bug into a loud build-time
error — that enforcement is the whole point versus relying on
developers remembering the evolution rules.

## Key Takeaways

- A schema registry stores versioned schemas and enforces a
  compatibility mode, rejecting breaking changes at registration.
- Avro messages carry a 1-byte magic value plus a 4-byte schema id
  instead of the full schema; consumers fetch and cache schemas.
- Added fields need defaults, removed fields are skipped by readers,
  and renames count as delete-plus-add.
- BACKWARD (new reads old) is the common default; FULL suits systems
  where deploy order cannot be controlled.
