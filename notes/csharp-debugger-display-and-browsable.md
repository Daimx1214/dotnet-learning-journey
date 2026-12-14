# C# DebuggerDisplay and DebuggerBrowsable

Three attributes in `System.Diagnostics` control how your objects appear in the Visual Studio / VS Code debugger: `DebuggerDisplay`, `DebuggerBrowsable`, and `DebuggerTypeProxy`. They affect only the debugger experience — they have no effect on the running program's behavior, logging, or `ToString()`.

## DebuggerDisplay

By default the debugger shows the type name, or the result of `ToString()` if you overrode it. `DebuggerDisplay` lets you define a richer summary using `{Property}` placeholders:

```csharp
using System.Diagnostics;

[DebuggerDisplay("Order {Id} - {Status} - Total {Total} ({Items.Count} items)")]
public class Order
{
    public int Id { get; set; }
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}
```

Hovering over an `Order` now shows `Order 42 - Shipped - Total 199.50 (3 items)` instead of just the type name. Placeholders can reference properties, fields, and even parameterless methods like `{GetSummary()}`. Add the `nq` suffix (no quotes) to display a string without surrounding quotes: `{Status,nq}` shows `Shipped` instead of `"Shipped"`.

## DebuggerBrowsable

Applied to a field or property, `DebuggerBrowsable` controls whether it appears when you expand the object in the watch window:

```csharp
public class Customer
{
    public string Name { get; set; } = "";

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private string _cachedSearchKey = "";   // hidden entirely

    [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
    public List<Order> Orders { get; set; } = new(); // items shown directly under Customer
}
```

The states are `Collapsed` (the default: shown, expandable), `Never` (hidden — good for backing fields and caches), and `RootHidden` (the member itself is hidden but its children appear in its place — classic for collection wrapper types).

## DebuggerTypeProxy

When the shape you want to inspect is very different from the real fields, point the debugger at a proxy class. The proxy takes the instance in its constructor and exposes whatever properties you want shown:

```csharp
[DebuggerTypeProxy(typeof(OrderDebugView))]
[DebuggerDisplay("Order {Id} ({Items.Count} items)")]
public class Order
{
    public int Id { get; set; }
    public List<OrderItem> Items { get; set; } = new();

    private class OrderDebugView
    {
        private readonly Order _order;
        public OrderDebugView(Order order) => _order = order;

        public int ItemCount => _order.Items.Count;
        public decimal GrandTotal => _order.Items.Sum(i => i.Price * i.Quantity);
        [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
        public OrderItem[] Items => _order.Items.ToArray();
    }
}
```

This is how framework types like `List<T>` and `Dictionary<TKey, TValue>` present a clean view instead of their internal arrays and buckets.

## Pitfalls

- Placeholder expressions are evaluated in your process by the debugger. A property getter with side effects, or one that throws, will run (or fail) just by hovering — keep display expressions cheap and safe.
- `DebuggerDisplay` does not change `ToString()`, string interpolation, or logging output; it is debugger-only.
- Attributes are inherited: a derived class uses the base class's `DebuggerDisplay` unless it defines its own, and placeholders referencing base-only members still resolve.
- Over-hiding with `Never` can make real bugs harder to see; hide noise, not state you debug.

## Key Takeaways

- `[DebuggerDisplay("... {Property} ...")]` customizes the one-line summary; `{Prop,nq}` drops the quotes.
- `[DebuggerBrowsable(...)]` hides members (`Never`), shows them normally (`Collapsed`), or inlines their children (`RootHidden`).
- `[DebuggerTypeProxy(typeof(...))]` swaps in a whole alternative view for inspection.
- All three affect only the debugger — but their expressions still execute, so keep them side-effect free.
