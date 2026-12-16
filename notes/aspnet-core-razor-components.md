# Blazor Razor Components: Parameters, Events, and Lifecycle

A Razor component is a reusable piece of UI written in a `.razor` file that
mixes HTML markup with C# code. Components compose into a tree: a page renders
child components, passes data down through parameters, and receives
notifications back up through event callbacks. Blazor runs either on the
server over SignalR (Blazor Server) or in the browser via WebAssembly.

## A First Component with Parameters

```razor
@* ProductCard.razor *@
<div class="card">
    <h3>@Name</h3>
    <p>Price: @Price.ToString("C")</p>
    <button @onclick="() => OnAddToCart.InvokeAsync(Name)">Add to cart</button>
</div>

@code {
    [Parameter, EditorRequired] public string Name { get; set; } = "";
    [Parameter] public decimal Price { get; set; }
    [Parameter] public EventCallback<string> OnAddToCart { get; set; }
}
```

`[Parameter]` marks a public property as settable by the parent.
`EditorRequired` makes the compiler warn when a parent forgets to supply it.
Parameter properties must never be mutated by the component itself — the
parent owns the value and will overwrite it on the next render.

## Passing Data and Handling Events in the Parent

```razor
<ProductCard Name="Mechanical Keyboard" Price="79.99m"
             OnAddToCart="HandleAdd" />

<p>Cart items: @cart.Count</p>

@code {
    private readonly List<string> cart = new();

    private void HandleAdd(string productName) => cart.Add(productName);
}
```

`EventCallback<T>` is preferred over a plain `Action<T>` because Blazor knows
to re-render the parent after the callback completes, including when the
handler is `async`. With a raw delegate you would need `StateHasChanged()`.

## Lifecycle Methods

Components override lifecycle methods in a predictable order:

```csharp
protected override void OnInitialized() { /* once, at creation */ }

protected override async Task OnParametersSetAsync()
{
    // First render and whenever parameters change.
    product = await ProductService.GetAsync(ProductId);
}

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (firstRender)
    {
        // Safe place for JS interop: the DOM now exists.
        await JS.InvokeVoidAsync("initChart", "sales-chart");
    }
}
```

`OnInitialized` runs once; `OnParametersSet` runs every time the parent
supplies new parameter values. JavaScript interop must wait for
`OnAfterRenderAsync`, because during earlier phases there is no DOM yet —
especially with server prerendering, where the component renders twice.

## Worked Example: Two-Way Binding

`@bind-Value` is shorthand for passing `Value` down and handling
`ValueChanged` up, following the naming convention `X` + `XChanged`:

```razor
@* SearchBox.razor *@
<input value="@Value" @oninput="e => ValueChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty)" />

@code {
    [Parameter] public string Value { get; set; } = "";
    [Parameter] public EventCallback<string> ValueChanged { get; set; }
}
```

```razor
<SearchBox @bind-Value="searchText" />
<p>You typed: @searchText</p>
```

Each keystroke raises `ValueChanged`, the parent field updates, and the
paragraph re-renders — no manual `StateHasChanged` anywhere.

## Common Pitfalls

- Mutating a `[Parameter]` property inside the child; copy it to a private
  field in `OnParametersSet` if you need local editable state.
- Calling JS interop in `OnInitialized`; it fails during prerendering.
- Using `async void` event handlers, which swallow exceptions; return `Task`.
- Forgetting `@key` in loops, so Blazor reuses the wrong DOM/component state
  when list items are reordered or removed.
- Loading data in `OnParametersSetAsync` without checking whether the
  parameter actually changed, causing repeated database calls.

## Key Takeaways

- Parameters flow down, `EventCallback` notifications flow up.
- `EventCallback` triggers a parent re-render automatically; `Action` does not.
- `OnInitialized` runs once, `OnParametersSet` runs on every parameter change.
- JS interop belongs in `OnAfterRenderAsync(firstRender)`.
- `@bind-X` works when a component exposes `X` and `XChanged` as a pair.
