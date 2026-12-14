# Blazor PersistentComponentState

In a Blazor Web App (.NET 8) with prerendering enabled, a component renders twice: once on the server to produce the initial HTML, and again when the interactive circuit (or WebAssembly runtime) starts. Without help, `OnInitializedAsync` runs in both passes, so a database query or HTTP call happens twice. `PersistentComponentState` fixes this by serializing state from the prerender pass into the page, where the interactive pass picks it up.

## The Pattern

Inject `PersistentComponentState`, register a callback that saves your data, and try to restore it before fetching:

```razor
@inject PersistentComponentState ApplicationState
@implements IDisposable

@code {
    private List<WeatherForecast>? forecasts;
    private PersistingComponentStateSubscription subscription;

    protected override async Task OnInitializedAsync()
    {
        subscription = ApplicationState.RegisterOnPersisting(PersistData);

        if (!ApplicationState.TryTakeFromJson<List<WeatherForecast>>(
                "forecasts", out forecasts))
        {
            forecasts = await ForecastService.GetForecastsAsync();
        }
    }

    private Task PersistData()
    {
        ApplicationState.PersistAsJson("forecasts", forecasts);
        return Task.CompletedTask;
    }

    public void Dispose() => subscription.Dispose();
}
```

## How It Works

During prerendering, just before the HTML is sent, the framework invokes every registered persisting callback. `PersistAsJson(key, value)` serializes the value with `System.Text.Json` and embeds it in the page. When the component initializes again interactively, `TryTakeFromJson<T>(key, out value)` returns `true` and hands back the restored data, so the fetch is skipped. The key is a string you choose; use something unique per component and data item.

Note the "Take" in the name: the value is removed from the store when read, so a second component asking for the same key gets nothing.

## Disposal Matters

`RegisterOnPersisting` returns a `PersistingComponentStateSubscription`. Dispose it when the component is disposed, as above. If you skip disposal, the callback stays registered for the lifetime of the circuit and can fire later — persisting stale data and keeping the component alive in memory.

## When to Use It

- Data fetched during prerendering that is expensive or slow (database, external API).
- Avoiding a visible "flash" where prerendered content is replaced by a loading spinner during the second render.

It is not a general cache: the state lives only for the handoff from prerender to interactive, and only in that one page load. Navigating away and back fetches again.

## Pitfalls

- Only JSON-serializable data survives. Types with cycles, delegates, or non-public setters will fail or come back incomplete.
- The persisted JSON is embedded in the HTML sent to the browser — never persist secrets, tokens, or data the user should not see.
- Large payloads bloat the initial HTML; persist the data the first render needs, not everything.
- Forgetting `subscription.Dispose()` leaks the registration for the circuit's lifetime.
- If prerendering is disabled for the component, `TryTakeFromJson` simply returns `false` and the fetch runs normally — the pattern is safe either way.

## Key Takeaways

- Prerendering runs initialization twice; `PersistentComponentState` carries data across the handoff so the fetch runs once.
- Register with `RegisterOnPersisting`, save with `PersistAsJson`, restore with `TryTakeFromJson<T>`.
- Always dispose the returned subscription in the component's `Dispose`.
- Persisted state is visible in the page HTML and is single-use — treat it as a handoff, not a cache.
