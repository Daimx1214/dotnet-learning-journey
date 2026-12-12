# Blazor Enhanced Navigation and Forms

Blazor Web Apps (.NET 8 and later) use enhanced navigation to make
server-rendered pages feel like a single-page app: link clicks and
form posts are intercepted, the new page is fetched in the
background, and only the changed DOM is patched in place.

## How It Works

With the Blazor script loaded, clicking an internal link no longer
triggers a full page load. The browser fetches the target page,
diffs it against the current DOM, and preserves things like scroll
position and the state of elements marked to persist. If anything
goes wrong, it falls back to a normal full navigation.

## Enhanced Forms

Forms opt in with `data-enhance`, or automatically when using the
`EditForm` component with `Enhance` set. The submission is sent via
fetch and the response patches the page, so validation messages
appear without a reload.

```razor
<EditForm Model="Model" OnValidSubmit="Save" FormName="profile" Enhance>
    <DataAnnotationsValidator />
    <InputText @bind-Value="Model!.Name" />
    <ValidationMessage For="() => Model!.Name" />
    <button type="submit">Save</button>
</EditForm>
```

A plain HTML form can opt in the same way.

```html
<form method="post" data-enhance>
    <input name="email" />
    <button type="submit">Subscribe</button>
</form>
```

## Streaming Rendering

Enhanced navigation pairs well with streaming rendering: a component
marked with `[StreamRendering]` can render a placeholder first, then
stream in the completed markup over the same response once slow data
arrives. The patching mechanism swaps the placeholder for the real
content without client-side interactivity.

```razor
@attribute [StreamRendering]

@if (items is null)
{
    <p>Loading...</p>
}
else
{
    <ul>@foreach (var item in items) { <li>@item</li> }</ul>
}
```

## Pitfalls and When to Use

- Links to other sites, downloads, and anchors behave normally;
  add `data-enhance-nav="false"` to opt a link out explicitly.
- JavaScript that assumes a fresh page load may not re-run after an
  enhanced navigation; listen for the `enhancedload` event instead.
- Enhanced forms still post to the server and need antiforgery
  protection, which Blazor adds automatically for `EditForm`.
- It only applies to static server rendering; interactive components
  already update in place through their circuit or WebAssembly.

## Key Takeaways

- Enhanced navigation patches the DOM instead of reloading the page.
- `data-enhance` and `EditForm Enhance` do the same for form posts.
- Streaming rendering sends placeholders, then real content.
- Opt out per link with `data-enhance-nav="false"` when needed.
- Watch for scripts that assume full page loads.
