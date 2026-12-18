# Schema Evolution and Compatibility

In a distributed system, producers and consumers deploy at different times,
so old and new versions of a message or table always coexist for a while.
Schema evolution is the discipline of changing formats without breaking the
other side during that overlap.

## Three Kinds of Compatibility

- **Backward compatible:** new code can read data written by old code.
  (Upgrade consumers first, then producers.)
- **Forward compatible:** old code can read data written by new code.
  (Upgrade producers first, or old consumers must tolerate new fields.)
- **Full compatibility:** both directions hold, so deploy order does not
  matter. This is the safest target for event schemas in a registry.

## Rules That Keep You Compatible

1. **Add fields as optional with a sensible default.** Old readers ignore
   them; new readers handle their absence in old data.
2. **Never reuse a field number or name.** In Protobuf, field numbers are the
   identity — reusing number 3 for a different meaning corrupts old data.
   Reserve removed numbers/names so nobody reuses them by accident.
3. **Do not rename fields** in name-based formats (JSON, Avro); a rename is a
   delete plus an add, and old readers see the value vanish.
4. **Do not change a field's type** (e.g. `int` to `string`); add a new field
   instead and migrate.
5. **Be a tolerant reader:** ignore unknown fields, do not fail on extra data,
   and treat missing optional fields as defaults rather than errors.

```proto
message OrderPlaced {
  int32 order_id = 1;
  int32 customer_id = 2;
  // field 3 was "discount_code" (removed) — never reuse
  reserved 3;
  reserved "discount_code";
  string currency = 4;        // added later; old readers ignore it
  optional double total = 5;  // optional: absent in old messages
}
```

Format notes: Protobuf enforces the number discipline and ignores unknown
fields automatically. Avro resolves writer/reader schemas at read time and
needs defaults for added fields. Plain JSON has no enforcement at all — the
discipline is entirely on you, which is why schema registries exist for
event streams.

## Expand–Contract for Databases

The same idea applied to tables, in three deploy steps:

1. **Expand:** add the new column (nullable) or new table; old code ignores it.
2. **Migrate:** deploy code that writes both old and new, backfill existing
   rows, then switch reads to the new shape.
3. **Contract:** once nothing reads the old column, drop it in a later deploy.

Each step is backward compatible with the previous, so rolling deploys and
rollbacks stay safe. The failure mode to avoid is a single deploy that both
changes the schema and requires the new shape — any instance still running
old code breaks.

## Key Takeaways

- Old and new versions always coexist; design changes for that overlap.
- Add optional fields with defaults; never rename, retype, or reuse numbers.
- Tolerant readers (ignore unknown, default missing) make forward
  compatibility possible.
- For databases, use expand–contract: add, migrate, then remove — never all
  in one deploy.
