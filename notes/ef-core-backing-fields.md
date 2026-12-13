# EF Core Backing Fields

A backing field lets EF Core read and write a private field instead of a property, so the property
can enforce rules (validation, read-only exposure) without EF bypassing them — or, with the right
access mode, without EF triggering them at all.

## Naming Conventions

EF Core finds a backing field by convention when the field name matches the property name in one of
these forms (checked in this order):

- `_name` (underscore + camelCase)
- `m_name`
- `name` (exact camelCase)
- `_Name`, `m_Name`, `Name` (PascalCase variants)

```csharp
public class Blog
{
    private string _title = string.Empty;
    public int Id { get; set; }

    public string Title
    {
        get => _title;
        set => _title = value?.Trim() ?? throw new ArgumentNullException(nameof(value));
    }
}
```

Here `_title` is picked up for `Title` automatically; no configuration is needed. If several
candidate fields exist, configure explicitly.

## Explicit Configuration with HasField

```csharp
modelBuilder.Entity<Blog>()
    .Property(b => b.Title)
    .HasField("_title");
```

`HasField` is required when the field name matches no convention, and is a good idea anyway for
clarity in larger models. The field must exist on the entity (or a base type) with a compatible
type.

## PropertyAccessMode

`UsePropertyAccessMode` controls whether EF uses the property or the field:

- `PropertyAccessMode.Field` — always the field, even during construction from a query. Property logic (trimming, change notification) is skipped.
- `PropertyAccessMode.FieldDuringConstruction` — field while materializing, property afterwards. This is the default when a backing field exists.
- `PropertyAccessMode.PreferField` — field if one exists, else property.
- `PropertyAccessMode.PreferFieldDuringConstruction` — field during construction if present, then property; falls back to property.
- `PropertyAccessMode.Property` — always the property.

```csharp
modelBuilder.Entity<Blog>()
    .Property(b => b.Title)
    .HasField("_title")
    .UsePropertyAccessMode(PropertyAccessMode.Field);
```

Choose `Field` when the setter has side effects that must not run on load (for example raising
domain events); choose the default when loaded values should pass through the same validation as
user-set values.

## Encapsulated Collections

The classic use is a read-only collection property over a private list:

```csharp
public class Order
{
    private readonly List<OrderLine> _lines = new();
    public int Id { get; set; }
    public IReadOnlyCollection<OrderLine> Lines => _lines;
    public void AddLine(OrderLine line) => _lines.Add(line);
}
```

EF Core maps the navigation to the `_lines` field by convention and adds loaded lines directly to
it, while outside code can only add through `AddLine`, where invariants can be enforced.

## Pitfalls

- A `readonly` collection field works; a `readonly` scalar field does not — EF must be able to assign it (unless it is only ever set in a constructor EF uses).
- With `Field` access mode, a setter bug or normalization silently does not apply to loaded data; values come back exactly as stored.
- Renaming a field without updating `HasField` fails model building at startup, which is good — it fails loudly, not silently.

## Key Takeaways

- EF Core discovers backing fields by naming convention (`_name`, `m_name`, `name`, PascalCase variants) or via `HasField`.
- Default access is `FieldDuringConstruction`: field on load, property after.
- `PropertyAccessMode.Field` bypasses property logic entirely.
- Backing fields enable encapsulated collections: private list, read-only property, mutation only through methods.
