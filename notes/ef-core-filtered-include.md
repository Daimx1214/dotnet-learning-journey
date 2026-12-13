# EF Core Filtered Include

Since EF Core 5.0, `Include` accepts a filtered, ordered, and limited view of a collection navigation. Instead of loading every related row and trimming in memory, you push `Where`, `OrderBy`, `ThenBy`, `Skip`, and `Take` into the eager-loading query itself.

## Basic Filtered Include

```csharp
var blogs = await context.Blogs
    .Include(b => b.Posts
        .Where(p => p.PublishedOn >= cutoff)
        .OrderByDescending(p => p.PublishedOn)
        .Take(5))
    .ToListAsync();
```

Each blog arrives with at most its five most recent posts since the cutoff. The filter is translated to SQL — with a single query this typically becomes a `LEFT JOIN` against a subquery using `ROW_NUMBER()` or an `APPLY`, depending on the provider.

## What You Can Put Inside

Supported operators inside `Include` are `Where`, `OrderBy`, `OrderByDescending`, `ThenBy`, `ThenByDescending`, `Skip`, and `Take`. Anything else (for example `Select` projections or `GroupBy`) is not allowed there; project with a top-level `Select` instead when you need reshaping.

```csharp
var customers = await context.Customers
    .Include(c => c.Orders
        .Where(o => o.Status == OrderStatus.Open)
        .OrderBy(o => o.PlacedOn))
    .ThenInclude(o => o.Lines.Where(l => l.Quantity > 1))
    .ToListAsync();
```

`ThenInclude` chains work as usual, and each level can carry its own filter.

## The Filter Does Not Filter Parents

This is the most common misunderstanding: filtering the include does not remove parent entities that have no matching children. A blog with no recent posts still appears, with an empty `Posts` collection. To filter parents too, add a matching top-level `Where`:

```csharp
var blogs = await context.Blogs
    .Where(b => b.Posts.Any(p => p.PublishedOn >= cutoff))
    .Include(b => b.Posts.Where(p => p.PublishedOn >= cutoff))
    .ToListAsync();
```

## Tracking Implications

Filtered includes interact with change tracking in a way that surprises people: the navigation collection contains only the filtered subset, but the context may already track other children loaded earlier. EF Core does not remove already-tracked entities from the collection, so a second query with a different filter can appear to "ignore" the filter because previously loaded children are still attached. Use `AsNoTracking()` for read-only queries, or a fresh context, when you need the collection to match the filter exactly.

Also, saving changes after a filtered include is risky: code that assumes `blog.Posts` is the complete collection (for example, deleting posts not in a submitted list) will act on a partial view.

## Split Queries

Filtered includes combine well with `AsSplitQuery()`, which loads each collection in its own SQL statement and avoids cartesian explosion when including several collections:

```csharp
var blogs = await context.Blogs
    .AsSplitQuery()
    .Include(b => b.Posts.Where(p => p.IsPublished).Take(10))
    .Include(b => b.Tags)
    .ToListAsync();
```

The trade-off is more round trips and no single consistent snapshot across the queries unless you wrap them in a transaction.

## Pitfalls

- `Take` without `OrderBy` inside an include is nondeterministic — always order before limiting.
- Filters are per-query only; they do not define a permanent filtered navigation on the model.
- Parameters captured in the filter are fine, but calling arbitrary C# methods inside it will fail translation.
- Do not use a filtered collection as proof that other children do not exist.

## Key Takeaways

- `Include` supports `Where`, ordering, `Skip`, and `Take` since EF Core 5.
- The filter trims children only; parents with no matches still return.
- Already-tracked children can pollute the filtered collection — prefer `AsNoTracking()` or a fresh context for exact results.
- Pair with `AsSplitQuery()` to avoid cartesian explosion.
- Never treat a filtered collection as the complete set when saving.
