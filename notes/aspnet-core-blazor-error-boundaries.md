# Blazor Error Boundaries

An unhandled exception during rendering can tear down a whole Blazor circuit or WebAssembly app.
`ErrorBoundary` (in `Microsoft.AspNetCore.Components.Web`) contains that failure to one region of
the UI: it renders fallback content, logs the exception, and lets the rest of the page keep working.

## Basic Usage

Wrap the risky subtree. `ChildContent` is the normal UI; `ErrorContent` receives the caught
`Exception` as its context.

```razor
<ErrorBoundary @ref="_boundary">
    <ChildContent>
        <OrderGrid Orders="_orders" />
    </ChildContent>
    <ErrorContent Context="ex">
        <p class="alert">Something went wrong loading orders.</p>
        <button @onclick="Recover">Try again</button>
    </ErrorContent>
</ErrorBoundary>

@code {
    private ErrorBoundary? _boundary;

    private void Recover() => _boundary?.Recover();
}
```

If you omit `ErrorContent`, a default error message is rendered instead.

## Recovering and MaximumErrorCount

Once an error is caught, the boundary stays in its error state until `Recover()` is called, which
clears the captured errors and re-renders `ChildContent`. Recover only helps if the cause is gone
(data reloaded, state fixed); otherwise the child throws again immediately.

`MaximumErrorCount` (default 100) caps how many errors one boundary will capture. It exists to stop
an infinite error-render loop: past the limit, further exceptions are no longer handled by the
boundary and propagate.

```razor
<ErrorBoundary MaximumErrorCount="5"> ... </ErrorBoundary>
```

## Logging

By default the boundary logs the exception through `ILogger` at error level. To add your own
handling (telemetry, a toast), subclass it and override `OnErrorAsync`:

```csharp
public class LoggingErrorBoundary : ErrorBoundary
{
    [Inject] private ILogger<LoggingErrorBoundary> Logger { get; set; } = default!;

    protected override Task OnErrorAsync(Exception exception)
    {
        Logger.LogError(exception, "UI section failed");
        return base.OnErrorAsync(exception);
    }
}
```

Never show `ex.Message` or a stack trace to end users in production; show a friendly message and
keep details in the log.

## What It Cannot Catch

- Rendering and lifecycle exceptions in descendants (`OnInitialized`, `OnParametersSet`, markup evaluation) are caught.
- Event handlers: exceptions in `@onclick` and other handlers are **not** caught by a surrounding boundary in the same way users expect — in Blazor Server they surface as circuit-fatal errors unless you handle them with try/catch inside the handler itself.
- Fire-and-forget async work (`async void`, unawaited tasks, timers) runs outside the renderer's synchronization context, so its exceptions escape. Await tasks, or catch inside them.
- Errors in the `ErrorContent` itself, and errors outside the boundary (for example in a parent layout), are not contained by it.

So the boundary is a safety net for rendering, not a replacement for try/catch around data loading
and event handling.

## Pitfalls

- Placing one boundary around the whole app: one bad widget blanks everything. Prefer several small boundaries around independent panels.
- Calling `Recover()` without fixing the cause just re-throws.
- In Blazor Server, an unhandled exception outside a boundary terminates the circuit and the user must reload; boundaries are what keep a section failure local.

## Key Takeaways

- `ErrorBoundary` renders `ErrorContent` when a descendant throws during rendering or lifecycle, keeping the rest of the page alive.
- `Recover()` clears the error state and retries `ChildContent`.
- `MaximumErrorCount` (default 100) guards against error-render loops.
- Subclass and override `OnErrorAsync` for custom logging/telemetry.
- Event-handler and unawaited-async exceptions escape it — catch those where they happen.
