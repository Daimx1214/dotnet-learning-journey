# EF Core Naming Conventions

EF Core maps entities to tables by convention, and the defaults are
sensible but rarely match an existing database's style (for example
`snake_case` in PostgreSQL). There are three levels of control:
conventions, fluent configuration, and custom convention plugins.

## Default conventions

- Table name = `DbSet` property name (or entity type name).
- Column name = property name.
- Primary key = property named `Id` or `<Type>Id`.
- Foreign key = `<Navigation>Id` or `<PrincipalType>Id`.

```csharp
public class BlogPost
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int AuthorId { get; set; }
    public Author Author { get; set; } = null!;
}

public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
// Table: BlogPosts, columns: Id, Title, AuthorId
```

## Fluent overrides

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<BlogPost>(entity =>
    {
        entity.ToTable("blog_posts");
        entity.Property(p => p.Title).HasColumnName("title");
        entity.HasIndex(p => p.AuthorId).HasDatabaseName("ix_posts_author");
    });
}
```

Fluent configuration always wins over conventions and attributes.

## snake_case for PostgreSQL

The community package `EFCore.NamingConventions` applies a global
style in one line:

```csharp
optionsBuilder
    .UseNpgsql(connectionString)
    .UseSnakeCaseNamingConvention();
```

`BlogPosts` becomes `blog_posts`, `AuthorId` becomes `author_id`,
and index/constraint names follow the same style. Apply it from the
very first migration: renaming everything later produces a huge,
risky migration.

## Worked example

Entity `OrderLine` with properties `Id`, `OrderId`, `UnitPrice`,
exposed as `DbSet<OrderLine> OrderLines`:

| Style | Table | Columns |
|-------|-------|---------|
| Default | `OrderLines` | `Id`, `OrderId`, `UnitPrice` |
| snake_case | `order_lines` | `id`, `order_id`, `unit_price` |

The C# code is identical in both cases; only the naming convention
changes the generated DDL and SQL.

## Custom conventions (EF Core 7+)

For house rules beyond casing, implement `IModelFinalizingConvention`
and register it in `ConfigureConventions`. This runs after the model
is built and can rename tables/columns systematically, e.g. prefixing
every table with `app_`.

## Pitfalls

- Renaming a property generates a drop/add column migration unless EF
  detects the rename; review migrations before applying them.
- Reserved words (`Order`, `User`) need quoting or renaming; EF quotes
  identifiers, but hand-written SQL may not.
- Mixing styles (some tables PascalCase, some snake_case) makes raw
  SQL painful; pick one convention project-wide.
- Attributes like `[Table("...")]` work, but fluent config keeps the
  domain model persistence-ignorant.

## Key Takeaways

- Defaults: table from `DbSet` name, column from property name.
- Fluent API overrides conventions per entity.
- `UseSnakeCaseNamingConvention()` suits PostgreSQL; add it early.
- Custom conventions handle project-wide naming rules systematically.
