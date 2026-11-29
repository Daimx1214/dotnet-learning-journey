# C# Delegates and Events — Deep Dive

A delegate is a type-safe function pointer: a type that holds a reference to one or more methods with a matching signature. Events are a restricted form of delegate that only lets outside code subscribe and unsubscribe, never invoke or clear the list.

## Declaring and Using a Delegate

```csharp
public delegate int Transformer(int value);

public static int Double(int x) => x * 2;

Transformer t = Double;
int result = t(21); // 42
```

Delegates are immutable: combining two delegates creates a new delegate, it does not mutate either operand.

## Multicast Delegates

A delegate instance can hold an invocation list of several methods. `+` and `-` combine and remove entries:

```csharp
Action log = () => Console.WriteLine("first");
log += () => Console.WriteLine("second");
log(); // prints both lines, in subscription order

log -= () => Console.WriteLine("second"); // no-op: a different lambda instance
```

Removing a lambda only works if it is the exact same delegate instance that was added. This is the most common subscription-leak bug: an anonymous method added with `+=` can never be removed with `-=` unless the same reference is kept.

If a multicast delegate has a return value, only the result of the **last** method in the list is returned; the other return values are discarded. Exceptions are worse: an exception in an early handler stops the remaining handlers from running.

## Func, Action, and Predicate

Modern C# rarely needs custom delegate types — the built-ins cover most cases:

```csharp
Func<int, int, int> add = (a, b) => a + b;   // takes two ints, returns int
Action<string> print = s => Console.WriteLine(s); // takes a string, returns void
Predicate<int> isEven = n => n % 2 == 0;      // takes a value, returns bool
```

`Func` always returns a value (the last type parameter is the return type); `Action` always returns `void`. `Predicate<T>` is the older single-argument boolean form, still used by `List<T>.Find` and friends.

## Events vs Delegates

Declaring a field as an `event` wraps a delegate and restricts it:

```csharp
public class Counter
{
    public event EventHandler<int> CountChanged; // EventHandler<T> passes data in T

    private int _count;
    public void Increment()
    {
        _count++;
        CountChanged?.Invoke(this, _count);
    }
}
```

Outside code can only use `+=` and `-=` on `CountChanged`. It cannot call `counter.CountChanged(this, 5)`, assign `counter.CountChanged = null`, or read the invocation list. That is the whole point of events: the publisher owns invocation, subscribers only subscribe.

## The Standard Event Pattern

The .NET convention is `EventHandler` or `EventHandler<TEventArgs>` where the first argument is the sender and the second carries the data:

```csharp
public class DownloadCompletedEventArgs : EventArgs
{
    public required string FileName { get; init; }
    public required long Bytes { get; init; }
}

public event EventHandler<DownloadCompletedEventArgs>? DownloadCompleted;
```

`EventHandler<T>` requires `T : EventArgs`. For a simple value, `EventHandler<int>` is acceptable; for anything with more than one field, define a proper `EventArgs` subclass.

## Null-Conditional Invocation and Thread Safety

`CountChanged?.Invoke(this, _count)` looks atomic but is not quite: the compiler copies the delegate reference to a local before the null check, so a handler unsubscribing on another thread between the check and the call cannot cause a `NullReferenceException`. The subtle race is different — a handler can still be invoked once *after* it unsubscribed. Code that must never observe a stale handler should copy and null-check explicitly, or use a lock around subscribe/unsubscribe/invoke:

```csharp
private EventHandler<int>? _countChanged;
private readonly object _lock = new();

public event EventHandler<int>? CountChanged
{
    add { lock (_lock) { _countChanged += value; } }
    remove { lock (_lock) { _countChanged -= value; } }
}

protected virtual void OnCountChanged(int count)
{
    EventHandler<int>? handler;
    lock (_lock) { handler = _countChanged; }
    handler?.Invoke(this, count);
}
```

## Custom Add/Remove Accessors

The code above shows the explicit accessor form. It exists for cases like storing handlers in a custom collection, logging subscriptions, or the weak-event pattern below. Most code should use the field-like form (`public event EventHandler? X;`) and let the compiler generate the accessors.

## The Weak Event Pattern

A normal event subscription keeps the subscriber alive as long as the publisher lives — a classic memory leak when a short-lived object subscribes to a long-lived publisher (for example, a view subscribing to a static service). A weak event holds the subscriber through a `WeakReference`, so the subscriber can be garbage collected and the handler is dropped:

```csharp
// Concept: store WeakReference<EventHandler> entries, prune dead ones
// on each raise. WPF ships WeakEventManager for this; in plain .NET,
// a small hand-rolled list of WeakReference<T> is the usual approach.
```

In practice, prefer the simplest fix first: unsubscribe in `Dispose` or when the subscriber is done. Reach for weak events only when the publisher's lifetime is genuinely outside your control.

## Key Takeaways

- A delegate is a type-safe method reference; combining delegates creates a new instance and only the last return value survives.
- Events restrict a delegate so outside code can only subscribe and unsubscribe, never invoke or clear it.
- `Func`, `Action`, and `Predicate` cover most cases; custom delegate types are rarely needed.
- `?.Invoke` is null-safe, but a handler can still fire once after unsubscribing; lock around the invocation list if that matters.
- Anonymous lambdas added with `+=` cannot be removed unless the same delegate instance is kept.
- Events keep subscribers alive: unsubscribe in `Dispose`, or use weak references when the publisher outlives the subscriber.
