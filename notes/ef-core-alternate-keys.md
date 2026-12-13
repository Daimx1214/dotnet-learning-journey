# EF Core Alternate Keys

An alternate key is a property (or set of properties) that uniquely
identifies a row but is not the primary key — for example a unique
`EmployeeCode` alongside a surrogate `Id`. Its main purpose is to let a
foreign key reference that unique value instead of the primary key.

## Defining an Alternate Key

```csharp
public class Employee
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

modelBuilder.Entity<Employee>()
    .HasAlternateKey(e => e.EmployeeCode);
```

EF Core creates a unique index on `EmployeeCode` to enforce uniqueness in
the database. The properties must be non-nullable in practice: a key column
cannot contain NULL (SQL Server unique indexes allow only one NULL anyway).

## Foreign Keys Referencing an Alternate Key

A relationship can point at the alternate key using
`HasPrincipalKey`:

```csharp
public class Badge
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public Employee Employee { get; set; } = null!;
}

modelBuilder.Entity<Badge>()
    .HasOne(b => b.Employee)
    .WithMany()
    .HasForeignKey(b => b.EmployeeCode)
    .HasPrincipalKey(e => e.EmployeeCode);
```

The FK column type must match the alternate key's type exactly, including
length/collation considerations for strings.

## Alternate Key vs Primary Key vs Unique Index

- Primary key: one per table, the default FK target, never null.
- Alternate key: unique, non-null, and **can be referenced by a foreign
  key**. Backed by a unique index.
- Plain unique index (`HasIndex(...).IsUnique()`): enforces uniqueness but
  cannot be an FK target, and typically allows nulls depending on provider.

If nothing references it, a unique index is enough; reach for an alternate
key when another table genuinely joins on that value (legacy systems,
natural keys shared across services).

## Composite Alternate Keys

```csharp
modelBuilder.Entity<Enrollment>()
    .HasAlternateKey(e => new { e.StudentId, e.CourseId });
```

A referencing FK then needs both columns, in the same order:

```csharp
.HasForeignKey<Grade>(g => new { g.StudentId, g.CourseId })
.HasPrincipalKey<Enrollment>(e => new { e.StudentId, e.CourseId });
```

## Pitfalls

- Changing an alternate-key value that other rows reference requires
  cascade updates or fails; treat alternate keys as immutable.
- String alternate keys make wider indexes and FK columns than an `int`
  primary key — a real storage and join cost.
- Migrations add the unique index; if existing data already has duplicates,
  the migration fails until the data is cleaned.

## Key Takeaways

- `HasAlternateKey` declares a unique, non-null key besides the primary key.
- It is backed by a unique index in the database.
- Foreign keys can target it via `HasPrincipalKey`; a plain unique index
  cannot be targeted.
- Composite alternate keys are supported; FK column order must match.
- Prefer alternate keys only when something actually references them.
