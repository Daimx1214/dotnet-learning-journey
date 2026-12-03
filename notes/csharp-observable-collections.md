# Observable Collections in C#

## INotifyPropertyChanged

UI frameworks update the screen when a bound property changes, but only if the object tells them. `INotifyPropertyChanged` is that notification contract: a class raises `PropertyChanged` with the property name whenever a value changes.

```csharp
public sealed class Product : INotifyPropertyChanged
{
    private string _name = string.Empty;

    public string Name
    {
        get => _name;
        set
        {
            if (_name == value) return;
            _name = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
```

Skipping the equality check raises notifications even when nothing changed, which causes useless UI refreshes. The `CallerMemberName` attribute can fill in the property name automatically to avoid magic strings.

## ObservableCollection<T> and INotifyCollectionChanged

A `List<T>` never tells anyone it changed, so a list bound to a UI stays frozen after the first render. `ObservableCollection<T>` implements `INotifyCollectionChanged` and raises `CollectionChanged` on every `Add`, `Remove`, `Move`, `Replace`, and `Clear`:

```csharp
var products = new ObservableCollection<Product>();
products.CollectionChanged += (sender, e) =>
{
    Console.WriteLine($"Action: {e.Action}, new items: {e.NewItems?.Count ?? 0}");
};

products.Add(new Product { Name = "Keyboard" }); // Action: Add, new items: 1
products.RemoveAt(0);                            // Action: Remove
products.Clear();                                // Action: Reset
```

WPF, MAUI, and WinUI collection controls (`ListView`, `CollectionView`, `ItemsControl`) listen to this event and update only the affected rows instead of rebuilding the whole list.

## CollectionChanged Event Args

The `NotifyCollectionChangedEventArgs` describe exactly what changed:

- **Add** — `NewItems` holds the added items, `NewStartingIndex` their position.
- **Remove** — `OldItems` holds the removed items, `OldStartingIndex` their old position.
- **Replace** — both `OldItems` and `NewItems` are set (the indexer setter).
- **Move** — `OldStartingIndex` and `NewStartingIndex` describe the move.
- **Reset** — the whole collection changed (`Clear`, or a wholesale reload). `NewItems` and `OldItems` are null; the listener must re-read everything.

Handlers that assume `NewItems` is non-null will crash on a `Reset`, so always check `e.Action` first.

## Binding in WPF and MAUI

In WPF, set the collection as the `ItemsSource` (or bind a view-model property to it) and the framework subscribes to `CollectionChanged` automatically. The same applies in MAUI with `CollectionView.ItemsSource`. Two rules make binding work well: expose the collection as a read-only property (never replace the instance — mutate it instead, so the binding never loses its subscription), and raise `PropertyChanged` for the items themselves via `INotifyPropertyChanged` when an item's property changes, because the collection only reports items added or removed, not edits inside an item.

## Thread-Affinity Caveat

`ObservableCollection<T>` is **not thread-safe**, and UI controls require collection changes on the UI thread. Adding an item from a background thread throws in WPF ("This type of CollectionView does not support changes to its SourceCollection from a thread different from the Dispatcher thread") and behaves unpredictably in MAUI. Marshal the change to the UI thread:

```csharp
// WPF
Application.Current.Dispatcher.Invoke(() => products.Add(new Product { Name = "Mouse" }));

// MAUI
MainThread.BeginInvokeOnMainThread(() => products.Add(new Product { Name = "Mouse" }));
```

For heavy background loading, build a plain `List<T>` off-thread and then add the batch on the UI thread, or use a library that provides a thread-safe observable collection.

## ReadOnlyObservableCollection

When a view model should expose a collection that the UI can read but not modify, wrap it:

```csharp
private readonly ObservableCollection<Product> _products = new();
public ReadOnlyObservableCollection<Product> Products { get; }

public ShopViewModel()
{
    Products = new ReadOnlyObservableCollection<Product>(_products);
}
```

The wrapper forwards `CollectionChanged` events, so the UI still updates when the private collection changes, but consumers cannot call `Add` or `Remove` on the public property. The view model keeps full control over mutations.

## Key Takeaways

- `INotifyPropertyChanged` notifies the UI when a property value changes; always guard the setter with an equality check.
- `ObservableCollection<T>` raises `CollectionChanged` on Add, Remove, Replace, Move, and Reset, which is what makes bound lists update live.
- Check `e.Action` before reading `NewItems`/`OldItems` — a `Reset` leaves both null.
- Never replace the bound collection instance; mutate it, and raise `PropertyChanged` on items for in-place edits.
- Collection changes must happen on the UI thread; build lists off-thread and marshal the update.
- `ReadOnlyObservableCollection<T>` exposes a live, read-only view of a private observable collection.
