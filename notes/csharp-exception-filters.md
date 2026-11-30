# Exception Filters in C#

An exception filter is a `when` clause on a `catch` block. The filter runs before the `catch` body — and crucially, before the stack is unwound. If the filter returns `false`, the exception keeps propagating as if the `catch` never existed: the stack stays intact, and an outer handler (or a crash dump) sees the original call stack. That one property makes filters far more than syntactic sugar.

## The Basics

```csharp
try
{
    await orderService.PlaceOrderAsync(order);
}
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
{
    // Only 429s land here; other HttpRequestExceptions propagate untouched.
    await Task.Delay(TimeSpan.FromSeconds(5));
    await orderService.PlaceOrderAsync(order);
}
catch (HttpRequestException ex)
{
    logger.LogError(ex, "Order request failed");
    throw;
}
```

Without the filter, the first `catch` would swallow every `HttpRequestException` and you would have to re-throw the ones you did not want — and a re-throw from inside a `catch` still unwinds the stack to that point. With the filter, non-matching exceptions never enter the handler at all.

## Logging Without Unwinding the Stack

```csharp
try
{
    ProcessPayment(payment);
}
catch (Exception ex) when (LogAndContinue(ex))
{
    // This body never runs: the filter logs, then returns false,
    // so the exception propagates with its full original stack.
    throw; // unreachable
}

bool LogAndContinue(Exception ex)
{
    logger.LogError(ex, "Payment failed for order {OrderId}", payment.OrderId);
    return false; // do not handle — let it propagate
}
```

This is the classic filter trick: log an exception at the exact point it occurs without disturbing it. A plain `catch` + `throw;` also preserves the stack, but only from the `catch` point — frames between the throw site and the `catch` are already gone. The filter runs before any unwinding, so a debugger or dump sees the complete stack.

## Retry Patterns

```csharp
var attempt = 0;
while (true)
{
    try
    {
        return await api.FetchAsync(id);
    }
    catch (HttpRequestException ex) when (IsTransient(ex) && attempt < 3)
    {
        attempt++;
        var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt)); // 2s, 4s, 8s
        logger.LogWarning(ex, "Transient failure, retry {Attempt} in {Delay}", attempt, delay);
        await Task.Delay(delay);
    }
}

static bool IsTransient(HttpRequestException ex) =>
    ex.StatusCode is HttpStatusCode.RequestTimeout
        or HttpStatusCode.TooManyRequests
        or HttpStatusCode.InternalServerError
        or HttpStatusCode.BadGateway
        or HttpStatusCode.ServiceUnavailable
        or HttpStatusCode.GatewayTimeout;
```

Filters keep retry logic readable: the `catch` clause states the retry condition, and the body does the waiting. The same structure also expresses "retry only this exception, only this many times" without nested `if`s or re-throws. For production code, prefer a library like Polly for retries — but the filter pattern is what Polly is formalising, and it is fine for simple cases.

## Rules and Gotchas

- A filter must be a side-effect-free expression in principle — but the logging trick above deliberately uses a side effect. Keep filter side effects to logging only; never mutate state in a filter, because the runtime may evaluate it more than once in some scenarios.
- Filters cannot be `async` and cannot `await`. If the condition needs an async call, restructure the code instead.
- A filter can reference locals and parameters from the enclosing scope, which is how the `attempt < 3` check works.
- `catch (Exception ex) when (false)` never catches — a trick sometimes used to attach a conditional breakpoint in a debugger without changing behaviour.

## Key takeaways

- A `when` filter runs before the stack unwinds; if it returns `false`, the exception propagates as if the `catch` did not exist.
- Use filters to catch only specific cases (e.g. HTTP 429) instead of catching broadly and re-throwing.
- A filter that logs and returns `false` records the exception without disturbing its stack — ideal for diagnostics.
- Filters express retry conditions cleanly, but for production retries prefer Polly.
- Filters cannot be async; keep their side effects limited to logging.
