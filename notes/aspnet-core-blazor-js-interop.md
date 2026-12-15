# JavaScript Interop in Blazor

Blazor covers most UI work in C#, but browser APIs like `localStorage`, clipboard, maps, and charting libraries still live in JavaScript. JS interop is the bridge: `IJSRuntime` calls JS from C#, and `[JSInvokable]` methods let JS call back into .NET.

## Calling JavaScript from C#

```csharp
@inject IJSRuntime JS

<button @onclick="CopyAsync">Copy</button>

@code {
    private async Task CopyAsync()
    {
        // InvokeVoidAsync: no return value. InvokeAsync<T>: typed result.
        await JS.InvokeVoidAsync("navigator.clipboard.writeText", "hello");
        bool ok = await JS.InvokeAsync<bool>("confirm", "Copied. Continue?");
    }
}
```

Arguments and return values are JSON-serialized. Stick to primitives,
strings, arrays, and plain DTOs; cyclic object graphs and `Stream` (except
via the dedicated stream APIs) will not survive the trip.

## JS Isolation Modules (Preferred)

Global functions pollute `window` and clash between libraries. The modern pattern is an ES module imported per component:

```javascript
// wwwroot/js/map.js
export function init(elementId, lat, lng) { /* ... */ }
export function dispose() { /* ... */ }
```

```csharp
private IJSObjectReference? _module;

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (firstRender)
    {
        _module = await JS.InvokeAsync<IJSObjectReference>(
            "import", "./js/map.js");
        await _module.InvokeVoidAsync("init", "map", 31.5, 74.3);
    }
}

public async ValueTask DisposeAsync()
{
    if (_module is not null)
    {
        await _module.InvokeVoidAsync("dispose");
        await _module.DisposeAsync();   // releases the JS-side reference
    }
}
```

Always dispose `IJSObjectReference`s; undisposed references leak on the JS side for the life of the circuit/page.

## Calling .NET from JavaScript

```csharp
private DotNetObjectReference<MyComponent>? _selfRef;

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (firstRender)
    {
        _selfRef = DotNetObjectReference.Create(this);
        await JS.InvokeVoidAsync("registerCallback", _selfRef);
    }
}

[JSInvokable]
public Task OnJsEvent(string payload) { /* handle */ return Task.CompletedTask; }
```

JS then calls `dotNetRef.invokeMethodAsync('OnJsEvent', payload)`. Dispose
the `DotNetObjectReference` with the component, or JS keeps the .NET object
alive. `[JSInvokable]` methods must be public; static ones are invoked via
`DotNet.invokeMethodAsync('AssemblyName', 'MethodName', ...)`.

## The Prerendering Caveat

With server prerendering (the default in Blazor Web App templates), your component first renders on the server where **there is no browser and no JS**. Calling `IJSRuntime` in `OnInitializedAsync` during prerender throws. The safe place is `OnAfterRenderAsync(firstRender: true)`, which only runs once the component is interactive in the browser. Guard data-loading so the prerender pass does not double-fetch.

## Pitfalls

- **Chatty interop in Blazor Server:** every call is a SignalR round-trip;
  batch work into one JS function instead of looping from C#.
- **Forgetting disposal** of module references and `DotNetObjectReference`s.
- **Assuming JS is ready** in `OnInitialized` — see prerendering above.
- **Huge payloads:** interop serializes to JSON; for large binary data use
  the streaming APIs (`IJSStreamReference`) instead of base64 strings.

## Key Takeaways

- `IJSRuntime.InvokeAsync<T>` / `InvokeVoidAsync` call JS; modules via
  `"import"` keep JS isolated and disposable.
- `DotNetObjectReference` + `[JSInvokable]` is the callback path back.
- During prerendering JS does not exist — do interop in
  `OnAfterRenderAsync` with `firstRender`.
