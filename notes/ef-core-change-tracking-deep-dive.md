# EF Core Change Tracking — Deep Dive

Every entity EF Core loads or attaches is watched by the `DbContext`'s change tracker. When you call `SaveChanges`, the tracker inspects each tracked entity's state and generates the right INSERT, UPDATE, or DELETE statements. Understanding this is what separates "EF Core magic" from "EF Core mystery".

## EntityState Values

Every tracked entity sits in exactly one state:

| State | Meaning |
|---|---|
| `Detached` | Not tracked by this context |
| `Unchanged` | Tracked, no changes since load |
| `Added` | Will be INSERTed on `SaveChanges` |
| `Modified` | Will be UPDATEd on `SaveChanges` |
| `Deleted` | Will be DELETEd on `SaveChanges` |

```csharp
var entry = context.Entry(product);
Console.WriteLine(entry.State); // e.g. Unchanged

entry.State = EntityState.Modified; // force an UPDATE of all columns
```

Setting state manually is how you tell EF Core about an entity it did not load itself — the classic disconnected-scenario move.

## DetectChanges and Snapshot Tracking

By default EF Core uses snapshot tracking: when an entity is loaded, the tracker takes a copy of its property values. `SaveChanges` (and `DetectChanges`) compares current values against the snapshot to find what changed. That comparison is the reason `SaveChanges` can be slow with thousands of tracked entities — it is an O(n) scan over every tracked entity.

```csharp
context.ChangeTracker.AutoDetectChangesEnabled = false;
// ... bulk work ...
context.ChangeTracker.DetectChanges(); // explicit scan when you want it
await context.SaveChangesAsync();
```

Turning off automatic detection is the standard bulk-insert optimization, but it is a loaded gun: while it is off, EF Core will not notice property changes you make, and `SaveChanges` will silently skip them.

Proxy tracking is the alternative: EF Core generates runtime proxies that report each property change immediately, so no snapshot scan is needed. It requires `UseLazyLoadingProxies` (or change-tracking proxies) and virtual properties, and it only works for entities created by the context, not `new`-ed by hand.

## Attach vs Add vs Update

These three methods answer "what should the tracker do with this detached entity?":

```csharp
context.Attach(product);   // state: Unchanged (assume it already exists)
context.Add(product);      // state: Added (INSERT it)
context.Update(product);   // state: Modified (UPDATE all columns)
```

- `Add` marks the entity **and its reachable graph** as `Added` — a whole object graph gets inserted.
- `Attach` marks the graph as `Unchanged`, so nothing is written until you change a property (or set a state explicitly).
- `Update` marks every property as modified, so the UPDATE writes every column even if only one changed. Prefer `Attach` + setting the one changed property, or `Entry(p).Property(x => x.Price).IsModified = true`, when you want a surgical update.

## TrackGraph

`ChangeTracker.TrackGraph` walks an entire object graph and lets you decide the state of each node individually — the right tool when a graph mixes new and existing entities:

```csharp
context.ChangeTracker.TrackGraph(order, node =>
{
    var entry = node.Entry;
    if (entry.Entity is OrderLine line)
    {
        entry.State = line.Id == 0 ? EntityState.Added : EntityState.Unchanged;
    }
    else
    {
        entry.State = EntityState.Unchanged;
    }
});
```

This is the pattern for saving a deserialized order with a mix of new lines (id 0) and existing lines (id > 0) in one call.

## AsNoTracking

Read-only queries should use `AsNoTracking()`: no snapshot is taken, no identity resolution happens, and the query runs faster with less memory.

```csharp
var products = await context.Products
    .AsNoTracking()
    .Where(p => p.Price > 100)
    .ToListAsync();
```

The trade-off: entities returned are not in the tracker, so changing them and calling `SaveChanges` does nothing — you must `Attach` them first. Also, the same row returned twice (for example from a join) comes back as two separate object instances, because identity resolution is part of tracking.

## Identity Resolution

Within one context, the tracker guarantees one object instance per key: loading the same `Customer` twice returns the same reference. This is the identity map, and it is why navigation properties line up after a query — `order.Customer` and a separately loaded `customer` are literally the same object. `AsNoTrackingWithIdentityResolution()` keeps that guarantee without full tracking, which is useful for read-only queries that join several entities.

## Change Tracker Events

The tracker raises events you can hook for auditing or validation:

```csharp
context.ChangeTracker.Tracked += (_, e) =>
    Console.WriteLine($"Tracking {e.Entry.Entity.GetType().Name} as {e.Entry.State}");

context.ChangeTracker.StateChanged += (_, e) =>
    Console.WriteLine($"{e.Entry.Entity.GetType().Name}: {e.OldState} -> {e.NewState}");
```

A common real use is stamping `CreatedAt`/`UpdatedAt` in an override of `SaveChanges`: iterate `ChangeTracker.Entries<IAuditable>()`, set `CreatedAt` for `Added` and `UpdatedAt` for `Modified`, before calling `base.SaveChanges()`.

## Key Takeaways

- The change tracker is a state machine: `Detached`, `Unchanged`, `Added`, `Modified`, `Deleted`.
- Snapshot tracking compares against a copy taken at load; `DetectChanges` is an O(n) scan, so disable it deliberately for bulk work.
- `Attach` assumes existing, `Add` inserts the whole graph, `Update` rewrites every column — choose deliberately.
- `AsNoTracking` is faster for reads but returns detached instances with no identity resolution.
- One context = one instance per key; `TrackGraph` lets you set states node by node in a mixed graph.
