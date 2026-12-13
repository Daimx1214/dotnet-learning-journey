# OrderedDictionary<TKey, TValue> in .NET 9

Before .NET 9, `OrderedDictionary` existed only as the non-generic `System.Collections.Specialized.OrderedDictionary`, forcing casts everywhere. .NET 9 adds `System.Collections.Generic.OrderedDictionary<TKey, TValue>`: a dictionary that preserves insertion order and also supports access by index.

## Basic Usage

```csharp
var scores = new OrderedDictionary<string, int>
{
    ["Ayesha"] = 92,
    ["Bilal"] = 85,
    ["Chen"] = 97,
};

foreach (var (name, score) in scores)
    Console.WriteLine($"{name}: {score}");
// Always Ayesha, Bilal, Chen — insertion order, guaranteed.

Console.WriteLine(scores[0]);        // 92, by index
Console.WriteLine(scores["Bilal"]);  // 85, by key
```

Unlike `Dictionary<TKey, TValue>`, whose enumeration order is an implementation detail you must not rely on, insertion order here is part of the contract.

## Key Operations

```csharp
scores.TryAdd("Daim", 88);          // false if key already exists
scores.Insert(1, "Eman", 90);       // insert at a specific position
scores.RemoveAt(0);                 // remove by index
scores.Remove("Bilal");             // remove by key

var (key, value) = scores.GetAt(0); // KeyValuePair at an index
scores.SetAt(0, "Eman", 91);        // replace key and value at an index

int index = scores.IndexOf("Chen"); // position of a key, or -1
```

Updating an existing key through the indexer keeps its original position; it does not move to the end. Removing a key and re-adding it puts it at the end, as a fresh insertion.

## Versus Dictionary and List

- `Dictionary`: fastest pure key lookup, no guaranteed order, no index access.
- `List<KeyValuePair<...>>`: ordered and indexable, but key lookup is O(n).
- `OrderedDictionary`: key lookup like a dictionary plus guaranteed order and O(1) index access, at the cost of extra memory for the ordering structure.

Reach for it when order is user-visible: form fields in declaration order, configuration sections, LRU-style caches where you evict from the front with `RemoveAt(0)`, or JSON-like structures you must serialise deterministically.

## Complexity

| Operation            | Cost  |
|----------------------|-------|
| Lookup by key        | O(1) average |
| Lookup by index      | O(1)  |
| Add / TryAdd         | O(1) average |
| Insert at index      | O(n)  |
| RemoveAt / Remove    | O(n)  |
| IndexOf(key)         | O(1) average |

Removals and mid-list inserts shift the ordered entries, hence O(n). If your workload is heavy on removals from the middle, a linked structure may suit better; for append-mostly ordered maps this type is ideal.

## Pitfalls

- It is not thread-safe; concurrent access needs external locking, same as `Dictionary`.
- Modifying the collection during enumeration throws, as with other collections — materialise with `ToList()` if you must mutate while iterating.
- `SetAt` can change the key at an index; if the new key already exists elsewhere it throws `ArgumentException`.
- It requires .NET 9+; on older targets you are back to the non-generic `Specialized.OrderedDictionary` or a hand-rolled list-plus-dictionary pair.

## Key Takeaways

- Generic `OrderedDictionary<TKey, TValue>` arrived in .NET 9.
- Insertion order is guaranteed; index access is O(1) via `GetAt`/indexer.
- `TryAdd`, `Insert`, `RemoveAt`, `SetAt`, and `IndexOf` cover ordered edits.
- Updating an existing key keeps its position; re-adding moves it to the end.
- Use it when order is part of the behaviour, not an accident.
