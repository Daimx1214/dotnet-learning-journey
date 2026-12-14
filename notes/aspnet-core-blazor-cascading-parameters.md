# Blazor Cascading Parameters

Cascading parameters pass a value from an ancestor component down to every descendant that asks for it, without threading a normal `[Parameter]` through each intermediate component. They suit ambient, subtree-wide values: the current theme, the signed-in user, a form's edit context, or a layout-level setting.

## Providing and Consuming a Value

Wrap a subtree in `CascadingValue<T>`; any descendant declares a matching `[CascadingParameter]` property and Blazor fills it in by type.

```razor
@* App or layout component *@
<CascadingValue Value="@theme">
    <Router AppAssembly="@typeof(App).Assembly"> ... </Router>
</CascadingValue>

@code {
    private Theme theme = new() { IsDark = true };
}
```

```razor
@* Any descendant, however deep *@
<div class="@(Theme.IsDark ? "dark" : "light")">Hello</div>

@code {
    [CascadingParameter]
    public Theme Theme { get; set; } = default!;
}
```

The nearest ancestor `CascadingValue` of that type wins, so a nested `CascadingValue<Theme>` overrides the outer one for its own subtree only.

## Named Cascading Values

When two values of the same type flow down the same tree (for example two strings, or two `Theme` objects for different regions), matching by type alone is ambiguous. Give the value a `Name` and ask for it by name:

```razor
<CascadingValue Value="@primary" Name="PrimaryTheme">
    <CascadingValue Value="@sidebar" Name="SidebarTheme">
        <Dashboard />
    </CascadingValue>
</CascadingValue>
```

```csharp
[CascadingParameter(Name = "SidebarTheme")]
public Theme SidebarTheme { get; set; } = default!;
```

Named and unnamed values of the same type can coexist; a consumer with no `Name` only receives the unnamed one.

## IsFixed and Re-rendering

By default, when the `Value` supplied to `CascadingValue` changes, Blazor notifies every consumer and re-renders them, even if intermediate components do not re-render. This is what makes cascading values work for live state like a theme toggle.

If the value never changes after first render, set `IsFixed="true"`:

```razor
<CascadingValue Value="@appInfo" IsFixed="true">
    @ChildContent
</CascadingValue>
```

With `IsFixed`, Blazor skips change notification entirely, which avoids re-rendering the whole subtree when a parent re-renders. Use it for truly constant values (app version, static configuration). If you mark a value fixed and later change it, consumers keep the old value — that is the trade-off.

Note that notification triggers on the value reference/value changing at the `CascadingValue` component. Mutating a property inside the same object instance does not by itself notify consumers; supply a new instance (or call `StateHasChanged` where needed) so the change is observed.

## Cascading Parameters vs Dependency Injection

Both avoid manual parameter threading, but they solve different problems:

- **DI services** (`@inject`) are scoped to the app or circuit, shared everywhere, and are the right home for behaviour and stateful services (an `HttpClient` wrapper, a cart service). Changing service state does not automatically re-render components; you raise events yourself.
- **Cascading parameters** are scoped to a component subtree, can differ between sibling subtrees, and re-render consumers automatically when the value changes. They carry data, not behaviour.

A common pattern combines them: a scoped service holds the state, and a component near the root cascades the current snapshot so descendants re-render when it changes. Blazor itself uses cascading values internally — `EditForm` cascades an `EditContext`, and authentication cascades `Task<AuthenticationState>`, which is why `[CascadingParameter] Task<AuthenticationState>` works in components.

## Pitfalls

- Forgetting the wrapper: a `[CascadingParameter]` with no matching ancestor `CascadingValue` is simply `null` (or default) — no error is thrown, so null-check or make sure the provider is really an ancestor.
- Cascading a value type like `int` or `bool` without a name is fragile, because any other unnamed cascading `int` in the tree collides; wrap it in a small class or name it.
- Overusing cascading values for everything turns data flow invisible; if only one child needs the value, a normal `[Parameter]` is clearer.
- `IsFixed="true"` on a value that does change leads to stale UI that is hard to debug.

## Key Takeaways

- `CascadingValue<T>` supplies a value to all descendants; `[CascadingParameter]` receives it by type, nearest ancestor wins.
- Use `Name` when several values of the same type flow through one tree.
- Changing the value re-renders consumers automatically; `IsFixed="true"` opts out for constant values.
- DI is app/circuit-wide behaviour and state; cascading is subtree-scoped data with built-in re-rendering.
