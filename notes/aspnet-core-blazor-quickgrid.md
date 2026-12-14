# Blazor QuickGrid Component

`QuickGrid` is the data-grid component built into Blazor in .NET 8 (`Microsoft.AspNetCore.Components.QuickGrid` namespace). It renders a sortable, pageable table from an `IQueryable<T>` with very little markup — ideal for admin lists and dashboards where a full third-party grid is overkill.

## Basic Grid

```razor
@using Microsoft.AspNetCore.Components.QuickGrid

<QuickGrid Items="people">
    <PropertyColumn Property="@(p => p.Name)" Sortable="true" />
    <PropertyColumn Property="@(p => p.Age)" Sortable="true" />
    <PropertyColumn Property="@(p => p.City)" />
</QuickGrid>

@code {
    private IQueryable<Person> people = new List<Person>
    {
        new("Ali", 21, "Multan"),
        new("Bilal", 23, "Lahore"),
        new("Chen", 20, "Karachi"),
    }.AsQueryable();

    private record Person(string Name, int Age, string City);
}
```

`Items` takes an `IQueryable<T>`, which is the key design point: sorting and paging are expressed as query operations. With an in-memory list they run in memory; with EF Core's `DbSet` they translate to SQL `ORDER BY`/`Skip`/`Take`, so only the visible page is fetched.

## Columns

- `PropertyColumn` displays a property via a lambda and can sort by it (`Sortable="true"`). Use `Title` to override the header text and `Format` for numbers/dates, e.g. `Format="yyyy-MM-dd"`.
- `TemplateColumn` gives full control over cell markup through `ChildContent`, with the row item available as `context`:

```razor
<TemplateColumn Title="Actions">
    <button @onclick="() => Edit(context)">Edit</button>
</TemplateColumn>
```

Clicking a sortable column header toggles ascending/descending; the grid re-runs the query with the new ordering. Sorting by a `TemplateColumn` is possible by supplying a `SortBy` expression.

## Pagination

Create a `PaginationState`, pass it to the grid, and render a `Paginator`:

```razor
<QuickGrid Items="people" Pagination="pagination">
    <PropertyColumn Property="@(p => p.Name)" Sortable="true" />
</QuickGrid>

<Paginator State="pagination" />

@code {
    private PaginationState pagination = new() { ItemsPerPage = 10 };
}
```

The paginator shows page navigation and the item count. `pagination.SetCurrentPageIndexAsync(index)` lets you jump to a page from code, and the `CurrentPageChanged` event fires when the page changes.

## Virtualization and ItemsProvider

For very long lists without paging, set `Virtualize="true"` and the grid renders only the rows in view, fetching more as you scroll. For data that is not an `IQueryable` — say a REST API — supply an `ItemsProvider` delegate instead of `Items`; it receives start index, count, and sort information and returns a `GridItemsProviderResult<T>` with the items and total count. Virtualization and pagination are alternatives: use one or the other, not both.

## Pitfalls

- `Items` must be `IQueryable<T>`, not `IEnumerable<T>` — call `.AsQueryable()` on lists.
- With EF Core, the grid executes queries during rendering; use a `DbContext` factory (`IDbContextFactory<T>`) rather than a scoped context shared across components, to avoid concurrent-operation errors.
- Sorting requires the provider to support it; a custom `ItemsProvider` must apply the requested sort itself.
- QuickGrid is intentionally minimal — no built-in filtering UI, grouping, or editing. Add filter inputs yourself and reassign `Items` with a filtered query.

## Key Takeaways

- `QuickGrid` (.NET 8, `Microsoft.AspNetCore.Components.QuickGrid`) renders a sortable table from `IQueryable<T>` with `PropertyColumn`/`TemplateColumn`.
- Because it works over `IQueryable`, sorting and paging can execute in SQL via EF Core.
- `PaginationState` + `Paginator` add paging; `Virtualize` or a custom `ItemsProvider` handle long or API-backed lists.
- It is a lean built-in grid — filtering and editing are yours to add.
