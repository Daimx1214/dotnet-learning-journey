# Blazor Sections (SectionOutlet and SectionContent)

Sections, added in .NET 8, let a layout reserve a placeholder that individual pages fill with their own content — a page-specific toolbar, extra header actions, or a footer note. The layout decides *where* the content goes; the page decides *what* it is, without the layout knowing anything about the page. Both components live in the `Microsoft.AspNetCore.Components.Sections` namespace.

## Defining an Outlet in the Layout

Place a `SectionOutlet` where the page-supplied content should appear, identified by a `SectionName`:

```razor
@* MainLayout.razor *@
@using Microsoft.AspNetCore.Components.Sections
@inherits LayoutComponentBase

<header>
    <h1>My App</h1>
    <SectionOutlet SectionName="top-bar" />
</header>

<main>@Body</main>

<footer>
    <SectionOutlet SectionName="footer-note" />
</footer>
```

If no page supplies content for an outlet, it simply renders nothing.

## Supplying Content from a Page

A page (or any descendant component) renders a `SectionContent` with the matching name. The content appears in the outlet, not where the `SectionContent` tag sits in the page markup:

```razor
@page "/orders"
@using Microsoft.AspNetCore.Components.Sections

<SectionContent SectionName="top-bar">
    <button @onclick="Export">Export orders</button>
</SectionContent>

<h2>Orders</h2>
@* page body *@
```

When the page navigates away, its `SectionContent` is disposed and the outlet empties automatically — there is no manual cleanup, which is the main advantage over hand-rolled "layout state" services.

## Multiple Sections and Strongly-Typed IDs

A layout can define as many outlets as it needs, each with its own name, and a page can fill any subset of them. String names work, but a typo silently renders nothing. For shared sections, define a static `SectionId` and use it on both sides:

```csharp
using Microsoft.AspNetCore.Components.Sections;

public static class AppSections
{
    public static readonly SectionId TopBar = new();
    public static readonly SectionId FooterNote = new();
}
```

```razor
<SectionOutlet SectionId="AppSections.TopBar" />
```

```razor
<SectionContent SectionId="AppSections.TopBar">
    <span>3 items selected</span>
</SectionContent>
```

Use either `SectionName` or `SectionId` on a given outlet/content pair, not both.

## Typical Use Cases

- **Page-specific toolbar actions** in a shared header (Save, Export, New) that only some pages have.
- **Dynamic page titles or breadcrumbs** rendered by the layout but decided by the page.
- **Contextual side panels or footer notes** that appear for one feature area only.

Sections also work with static server-side rendering, so a page rendered on the server can still fill a layout outlet — something event-based layout services cannot do without interactivity.

## Pitfalls

- Only one `SectionContent` can target an outlet at a time. If several components render content for the same outlet, the last one rendered wins and the others are not shown.
- A name mismatch between outlet and content fails silently: the content just never appears. Prefer `SectionId` for anything used in more than one place.
- Content is rendered in the outlet's location in the component tree, so cascading values and CSS scoping follow the outlet's position, not the page's. Keep that in mind for styling and for `[CascadingParameter]` lookups inside section content.
- Sections move markup, not state: the content still belongs to the page component, so its event handlers and fields work as normal.

## Key Takeaways

- `SectionOutlet` in a layout marks a slot; `SectionContent` in a page fills it by matching `SectionName` or `SectionId`.
- Content is removed automatically when the supplying component is disposed or navigated away from.
- One content per outlet at a time — the last rendered wins.
- Ideal for per-page toolbars, titles, and footer notes, including under static SSR.
