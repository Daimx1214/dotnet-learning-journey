# Blazor Virtualize Component

Rendering a list of ten thousand rows creates ten thousand DOM elements, and the browser crawls. Blazor's built-in `Virtualize` component renders only the items currently visible in the scroll viewport (plus a small buffer), swapping content as the user scrolls. The list feels complete, but the DOM stays small.

## Basic Usage with Items

When the full collection is already in memory, pass it as `Items` and provide an `ItemContent` template:

```razor
<div style="height: 500px; overflow-y: auto;">
    <Virtualize Items="employees" Context="employee">
        <div class="row">
            <span>@employee.Name</span>
            <span>@employee.Department</span>
        </div>
    </Virtualize>
</div>

@code {
    private List<Employee> employees = LoadAll();
}
```

The scrollable container matters: `Virtualize` measures its parent (or the nearest scrollable ancestor) to decide how many items fit. Each item should have a consistent height, set with the `ItemSize` parameter (in pixels, default 50) so the component can compute scroll positions.

## Loading on Demand with ItemsProvider

When data lives on a server or in a database, use `ItemsProvider` instead. Blazor calls it with the start index and count it needs, and you return that slice plus the total count:

```razor
<Virtualize ItemsProvider="LoadEmployees" Context="employee" ItemSize="40">
    <ItemContent>
        <div class="row">@employee.Name</div>
    </ItemContent>
    <Placeholder>
        <div class="row">Loading...</div>
    </Placeholder>
</Virtualize>

@code {
    private async ValueTask<ItemsProviderResult<Employee>> LoadEmployees(
        ItemsProviderRequest request)
    {
        var page = await Api.GetEmployeesAsync(
            request.StartIndex, request.Count, request.CancellationToken);
        return new ItemsProviderResult<Employee>(page.Items, page.TotalCount);
    }
}
```

The `Placeholder` fragment renders while a slice is loading. Honour `request.CancellationToken`: fast scrolling issues overlapping requests, and stale ones should be abandoned. If the underlying data changes, call `RefreshDataAsync()` on a component reference (`@ref`) to reload.

## Tuning: ItemSize and OverscanCount

- `ItemSize`: assumed height of each item in pixels. If actual rows are taller or variable, scroll math drifts and items jump or overlap. Measure your row CSS and set it accurately.
- `OverscanCount`: extra items rendered above and below the viewport (default 3). Raising it smooths fast scrolling at the cost of more DOM; values like 5-10 are common for lightweight rows.

## When Not to Use It

- Short lists (under roughly 100 items): plain `@foreach` is simpler and lets the browser's find-in-page and printing work over all content.
- Variable-height items such as expandable cards or rich text blocks: the fixed `ItemSize` assumption fights you.
- Content that must be fully present for SEO, accessibility tooling, or Ctrl+F: virtualized items outside the viewport are not in the DOM.
- Paged data where users navigate by page number: use real pagination instead.

## Pitfalls

- No fixed-height scroll container means the component may render everything or nothing; give the parent an explicit height and `overflow-y: auto`.
- Forgetting `Placeholder` with `ItemsProvider` makes rows pop in abruptly.
- Returning a wrong `TotalCount` breaks the scrollbar size and end-of-list behaviour.
- In Blazor Server, every scroll-triggered load is a SignalR round trip; cache slices or prefer WebAssembly for very scroll-heavy screens.

## Key Takeaways

- `Virtualize` renders only visible items plus an overscan buffer.
- `Items` for in-memory lists; `ItemsProvider` for server-side slices.
- Set `ItemSize` to the real row height and tune `OverscanCount` for smoothness.
- Use `Placeholder` while slices load and honour the cancellation token.
- Skip it for short, variable-height, or must-be-in-DOM content.
