# Lazy Loading in EF Core

Lazy loading means a navigation property is loaded from the database automatically, the first time you access it — instead of up front with `Include`. It looks convenient, but it hides database queries inside property access, which is exactly how the N+1 query problem happens. EF Core supports it, but deliberately makes you opt in.

## Enabling Lazy Loading with Proxies

```csharp
// Install: Microsoft.EntityFrameworkCore.Proxies
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseLazyLoadingProxies()          // enables proxy-based lazy loading
           .UseSqlServer(connectionString));

public class Author
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Must be virtual so the proxy can override it.
    public virtual ICollection<Book> Books { get; set; } = new List<Book>();
}

// Now this triggers a query the moment Books is touched:
var author = await db.Authors.FirstAsync(a => a.Id == 1);
var count = author.Books.Count; // hidden SELECT * FROM Books WHERE AuthorId = 1
```

`UseLazyLoadingProxies` makes EF Core create a runtime subclass (a proxy) of your entity that overrides virtual navigation properties and loads them on first access. The requirements are strict: navigation properties must be `virtual`, the class must be `public` and non-sealed, and the context must still be alive when the property is accessed — after disposal, lazy loading throws.

## Lazy Loading Without Proxies: ILazyLoader

```csharp
public class Author
{
    private readonly ILazyLoader _lazyLoader;

    // Parameterless constructor for EF Core.
    private Author() { }

    public Author(ILazyLoader lazyLoader) => _lazyLoader = lazyLoader;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    private ICollection<Book>? _books;
    public ICollection<Book> Books
    {
        get => _lazyLoader.Load(this, ref _books);
        set => _books = value;
    }
}
```

`ILazyLoader` is injected by EF Core into the entity's constructor and loads the navigation on demand, without proxies or `virtual` members. It keeps your entities as plain classes and works with sealed types, but it adds boilerplate to every navigation property and couples the entity to EF Core infrastructure — a trade-off most teams find worse than the proxy approach.

## The N+1 Problem

```csharp
// 1 query for authors + N queries for each author's books = N+1 queries.
var authors = await db.Authors.ToListAsync();
foreach (var author in authors)
{
    Console.WriteLine($"{author.Name}: {author.Books.Count} books"); // one query per author
}

// Fix: load everything in 1-2 queries with Include.
var authors = await db.Authors
    .Include(a => a.Books)
    .ToListAsync();
```

This is the core danger: a loop that looks like pure in-memory code silently fires one query per iteration. With 100 authors, that is 101 round trips instead of one — and it usually only shows up in production, where the data is large. Eager loading with `Include`, explicit loading with `LoadAsync`, or a projection with `Select` all keep the query count visible and predictable.

## When to Use It — and When to Avoid It

Lazy loading is acceptable when you genuinely do not know in advance which navigations a caller needs — for example, a desktop app navigating an object graph interactively — and the result sets are small. Avoid it in web APIs and services: serialisers (System.Text.Json) touch every property, so returning an entity with lazy loading can trigger a cascade of queries during serialisation, or throw once the request-scoped context is disposed. In APIs, prefer explicit `Include` or DTO projections, which make the queries obvious and keep them inside the request.

## Key takeaways

- Lazy loading loads navigations on first access; enable it with `UseLazyLoadingProxies` (virtual navigations) or `ILazyLoader` (injected loader, no proxies).
- Proxies require `virtual` navigation properties and a live `DbContext`; accessing a navigation after disposal throws.
- The N+1 problem is the main risk: a loop over entities can fire one hidden query per item — use `Include` or projections instead.
- Avoid lazy loading in web APIs: serialisers can trigger query cascades, or fail after the context is disposed.
- Prefer eager loading or explicit loading in services; reserve lazy loading for small, interactive object graphs where the navigations needed are unpredictable.
