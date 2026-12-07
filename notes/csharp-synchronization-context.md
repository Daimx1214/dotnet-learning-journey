# SynchronizationContext in C#

A `SynchronizationContext` is an abstraction over "where should
this continuation run?" When you `await` something, the runtime
captures the current `SynchronizationContext` and posts the rest
of the method back to it. That is what makes `await` in a UI
event handler resume on the UI thread, so you can touch controls
after the await without marshalling manually.

## Two Worlds: UI Context vs ASP.NET Core (Null)

- **WPF / WinForms / MAUI:** there *is* a context — one per UI
  thread. Continuations are queued back to that thread. This is
  convenient, and it is also the source of the classic deadlock.
- **ASP.NET Core:** `SynchronizationContext.Current` is **null**.
  There is no request-affinity thread to return to; continuations
  run on any thread-pool thread. `ConfigureAwait(false)` is
  therefore a no-op in ASP.NET Core, and you cannot deadlock the
  way UI code can.
- **Console apps / background services:** also null, same as
  ASP.NET Core.

```csharp
// What context is active right now?
Console.WriteLine(SynchronizationContext.Current?.ToString() ?? "null");
// Console app: "null". WPF app: "System.Windows.Threading.DispatcherSynchronizationContext".
// ASP.NET Core request: "null".

async Task<string> FetchAsync()
{
    // Library code: no need to return to the caller's context.
    using var http = new HttpClient();
    string body = await http.GetStringAsync("https://example.com")
        .ConfigureAwait(false); // don't capture the caller's context
    return body;
}
```

## The Classic `.Result` Deadlock

This deadlocks in a UI app (WPF/WinForms) but not in ASP.NET Core:

```csharp
// UI event handler:
private void Button_Click(object sender, EventArgs e)
{
    string result = FetchAsync().Result; // BLOCKS the UI thread
}

async Task<string> FetchAsync()
{
    await Task.Delay(100); // posts the continuation to the UI context
    return "done";
}
```

Step by step:

1. `Button_Click` runs on the UI thread and calls `FetchAsync()`.
2. `FetchAsync` hits the `await`, captures the UI
   `SynchronizationContext`, and returns an incomplete task.
3. `.Result` blocks the UI thread, waiting for that task.
4. The delay completes and the continuation is posted to the UI
   context — which means it needs the UI thread.
5. The UI thread is blocked in step 3 and can never run the
   continuation. The task never completes. Deadlock.

The fix is to never block on async code: `await` all the way up
(`async void` is acceptable for a UI event handler), or use
`ConfigureAwait(false)` inside library code so the continuation
does not need the captured context. In ASP.NET Core the same code
does not deadlock, because there is no context to capture — the
continuation just runs on a thread-pool thread — but blocking with
`.Result` still wastes a thread and should be avoided.

## ConfigureAwait(false): When and Where

- **Library code:** use it. A library does not know its caller's
  context and usually has no reason to return to it. It avoids the
  deadlock above and skips one context-switch.
- **Application code (UI handlers, controllers):** usually omit
  it. In a UI handler you *want* to come back to the UI thread to
  update controls; in ASP.NET Core it changes nothing.
- It is not a performance trick for hot paths in ASP.NET Core —
  there is nothing to configure away. Its value is entirely about
  context capture in UI apps.

## Key Takeaways

- `SynchronizationContext` decides where an `await` continuation
  runs; UI apps have one per UI thread, ASP.NET Core and console
  apps have `null`.
- `.Result` or `.Wait()` on an async method inside a UI app
  deadlocks: the UI thread blocks waiting for a continuation that
  can only run on that same blocked thread.
- The same code does not deadlock in ASP.NET Core, because with a
  null context the continuation runs on any thread-pool thread —
  but blocking is still wasteful.
- Library code should use `ConfigureAwait(false)`; UI application
  code usually should not, since it wants to resume on the UI
  thread.
- The real fix for the deadlock is `await` all the way up, not a
  cleverer way to block.
